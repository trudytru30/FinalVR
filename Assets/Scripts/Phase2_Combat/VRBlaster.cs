using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Pistola M1911 de disparo hitscan (raycast) con cargadores.
    /// - Gatillo (Activate): dispara si hay cargador con balas.
    /// - Botón B de cualquier mano mientras se sujeta: saca el cargador, que cae al suelo.
    /// - Para recargar se acerca un cargador (Magazine) a la culata: entra solo.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class VRBlaster : MonoBehaviour
    {
        public Transform muzzle;
        public LineRenderer tracer;
        public float damage = 12f;
        public float range = 60f;
        public float fireInterval = 0.25f;
        [Tooltip("Balas de un cargador lleno (solo para el HUD).")]
        public int maxAmmo = 12;
        public LayerMask hitMask = ~(1 << 2); // todo menos Ignore Raycast

        [Header("Cargador")]
        [Tooltip("Punto de la culata donde encaja el cargador (su eje Y apunta hacia dentro del arma).")]
        public Transform magazineWell;
        [Tooltip("Distancia a la que un cargador cercano entra solo en la culata.")]
        public float insertRadius = 0.05f;
        public float ejectSpeed = 1.2f;

        [Header("Retroceso")]
        public Transform slide;
        public float slideKick = 0.025f;

        public Magazine CurrentMagazine { get; private set; }
        public bool HasMagazine => CurrentMagazine != null;
        public int Ammo => CurrentMagazine != null ? CurrentMagazine.Rounds : 0;
        public bool IsHeld => grab != null && grab.isSelected;

        XRGrabInteractable grab;
        InputAction ejectAction;
        Collider[] gunColliders;
        Vector3 slideRest;
        float nextFire;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            gunColliders = GetComponentsInChildren<Collider>(true);
            if (tracer != null) tracer.enabled = false;
            if (slide != null) slideRest = slide.localPosition;

            ejectAction = new InputAction("SacarCargador", InputActionType.Button);
            ejectAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            ejectAction.AddBinding("<XRController>{RightHand}/secondaryButton");
        }

        void OnEnable()
        {
            grab.activated.AddListener(OnActivated);
            ejectAction.performed += OnEjectPressed;
            ejectAction.Enable();
        }

        void OnDisable()
        {
            grab.activated.RemoveListener(OnActivated);
            ejectAction.performed -= OnEjectPressed;
            ejectAction.Disable();
        }

        void OnActivated(ActivateEventArgs args) => Fire();

        void OnEjectPressed(InputAction.CallbackContext ctx)
        {
            if (IsHeld) Eject();
        }

        void Update()
        {
            if (CurrentMagazine != null || magazineWell == null) return;

            // Un cargador que toca la culata entra solo
            Vector3 well = magazineWell.position;
            foreach (var m in Magazine.All)
            {
                if (m.IsSeated) continue;
                if (!m.IsHeld && Time.time - m.EjectTime < 0.8f) continue; // el que acaba de caer no vuelve a entrar
                if (DistanceToSegment(well, m.Bottom, m.Top) < insertRadius)
                {
                    Insert(m);
                    break;
                }
            }
        }

        public bool Insert(Magazine m)
        {
            if (m == null || CurrentMagazine != null || m.IsSeated || magazineWell == null) return false;
            m.Seat(this, magazineWell);
            CurrentMagazine = m;
            Haptic(0.6f, 0.1f);
            if (IsHeld) GameManager.Instance?.ShowMessage($"Cargador dentro ({m.Rounds})", 1f);
            return true;
        }

        public void Eject()
        {
            if (CurrentMagazine == null) return;
            var m = CurrentMagazine;
            CurrentMagazine = null;
            m.Release(-magazineWell.up * ejectSpeed);
            foreach (var gc in gunColliders)
                foreach (var mc in m.GetComponentsInChildren<Collider>())
                    if (gc != null && mc != null) Physics.IgnoreCollision(gc, mc);
            Haptic(0.3f, 0.06f);
            GameManager.Instance?.ShowMessage("Cargador fuera", 1f);
        }

        public void Fire()
        {
            if (Time.time < nextFire) return;
            nextFire = Time.time + fireInterval;

            if (CurrentMagazine == null)
            {
                Haptic(0.1f, 0.05f);
                GameManager.Instance?.ShowMessage("¡Sin cargador!\nCoge uno de una caja verde", 1.5f);
                return;
            }
            if (!CurrentMagazine.TakeRound())
            {
                Haptic(0.1f, 0.05f);
                GameManager.Instance?.ShowMessage("¡Cargador vacío!\nPulsa B para sacarlo", 1.5f);
                return;
            }

            Transform mz = muzzle != null ? muzzle : transform;
            Vector3 end = mz.position + mz.forward * range;
            bool hitSomething = false;

            if (Physics.Raycast(mz.position, mz.forward, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Collide))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<Health>();
                if (target != null && !PlayerRig.IsPlayer(hit.collider))
                {
                    target.TakeDamage(damage, DamageType.Bullet);
                    hitSomething = true;
                }

                if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                    hit.rigidbody.AddForceAtPosition(mz.forward * 4f, hit.point, ForceMode.Impulse);
            }

            ScoreManager.Instance?.RegisterShot(hitSomething);
            Haptic(0.5f, 0.08f);
            if (tracer != null) StartCoroutine(ShowTracer(mz.position, end));
            if (slide != null) StartCoroutine(SlideKick());
        }

        IEnumerator ShowTracer(Vector3 from, Vector3 to)
        {
            tracer.positionCount = 2;
            tracer.useWorldSpace = true;
            tracer.SetPosition(0, from);
            tracer.SetPosition(1, to);
            tracer.enabled = true;
            yield return new WaitForSeconds(0.05f);
            tracer.enabled = false;
        }

        IEnumerator SlideKick()
        {
            // La corredera retrocede y vuelve
            slide.localPosition = slideRest - Vector3.forward * slideKick;
            for (float t = 0; t < 0.08f; t += Time.deltaTime)
            {
                slide.localPosition = Vector3.Lerp(slideRest - Vector3.forward * slideKick, slideRest, t / 0.08f);
                yield return null;
            }
            slide.localPosition = slideRest;
        }

        static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector3.Distance(p, a + ab * t);
        }

        void Haptic(float amplitude, float duration)
        {
            if (grab.firstInteractorSelecting is XRBaseInputInteractor input)
                input.SendHapticImpulse(amplitude, duration);
        }
    }
}
