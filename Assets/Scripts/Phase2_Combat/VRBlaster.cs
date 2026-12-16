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
    /// - Para recargar se acerca un cargador (Magazine) a la empuñadura: lo coge el XRSocketInteractor
    ///   "Magazine Socket Interactor" (capa de interacción Magazine), igual que en la escena XR-Gun de referencia.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class VRBlaster : MonoBehaviour
    {
        public Transform muzzle;
        [Tooltip("Efectos del disparo (fogonazo, trazadora, impacto). Si falta, se usa la línea simple de 'tracer'.")]
        public GunEffects effects;
        public LineRenderer tracer;
        public float damage = 12f;
        public float range = 60f;
        public float fireInterval = 0.25f;
        [Tooltip("Balas de un cargador lleno (solo para el HUD).")]
        public int maxAmmo = 12;
        public LayerMask hitMask = ~(1 << 2); // todo menos Ignore Raycast

        [Header("Cargador")]
        [Tooltip("Socket de la empuñadura donde entra el cargador (capa de interacción Magazine), como en XR-Gun.")]
        public XRSocketInteractor magazineSocket;
        public float ejectSpeed = 1.2f;
        [Tooltip("Segundos que el socket queda desactivado tras sacar el cargador (para que no vuelva a entrar solo).")]
        public float ejectSocketPause = 0.8f;

        [Header("Retroceso")]
        public Transform slide;
        public float slideKick = 0.025f;

        public Magazine CurrentMagazine => magazineSocket != null && magazineSocket.hasSelection
            ? magazineSocket.firstInteractableSelected.transform.GetComponent<Magazine>() : null;
        public bool HasMagazine => CurrentMagazine != null;
        public int Ammo => CurrentMagazine != null ? CurrentMagazine.Rounds : 0;
        public bool IsHeld => grab != null && grab.isSelected;

        XRGrabInteractable grab;
        InputAction ejectAction;
        Vector3 slideRest;
        float nextFire;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (tracer != null) tracer.enabled = false;
            if (slide != null) slideRest = slide.localPosition;

            ejectAction = new InputAction("SacarCargador", InputActionType.Button);
            ejectAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            ejectAction.AddBinding("<XRController>{RightHand}/secondaryButton");
        }

        void OnEnable()
        {
            grab.activated.AddListener(OnActivated);
            if (magazineSocket != null) magazineSocket.selectEntered.AddListener(OnMagazineIn);
            ejectAction.performed += OnEjectPressed;
            ejectAction.Enable();
        }

        void OnDisable()
        {
            grab.activated.RemoveListener(OnActivated);
            if (magazineSocket != null) magazineSocket.selectEntered.RemoveListener(OnMagazineIn);
            ejectAction.performed -= OnEjectPressed;
            ejectAction.Disable();
        }

        void OnActivated(ActivateEventArgs args) => Fire();


        void OnEjectPressed(InputAction.CallbackContext ctx)
        {
            if (IsHeld) Eject();
        }

        void OnMagazineIn(SelectEnterEventArgs args)
        {
            var m = args.interactableObject.transform.GetComponent<Magazine>();
            if (m == null || !IsHeld) return;
            Haptic(0.6f, 0.1f);
            GameManager.Instance?.ShowMessage($"Recargada: {m.Rounds} balas", 1f);
        }

        public void Eject()
        {
            var m = CurrentMagazine;
            if (m == null) return;
            var manager = magazineSocket.interactionManager;
            if (manager != null) manager.SelectExit((IXRSelectInteractor)magazineSocket, (IXRSelectInteractable)m.Grab);
            StartCoroutine(EjectRoutine(m));
            Haptic(0.3f, 0.06f);
            GameManager.Instance?.ShowMessage("Cargador soltado", 1f);
        }

        IEnumerator EjectRoutine(Magazine m)
        {
            magazineSocket.socketActive = false;
            Vector3 v = -magazineSocket.attachTransform.up * ejectSpeed;
            yield return new WaitForFixedUpdate();
            if (m != null && !m.Body.isKinematic) m.Body.linearVelocity = v;
            yield return new WaitForSeconds(ejectSocketPause);
            magazineSocket.socketActive = true;
        }

        public void Fire()
        {
            if (Time.time < nextFire) return;
            nextFire = Time.time + fireInterval;

            if (CurrentMagazine == null)
            {
                Haptic(0.1f, 0.05f);
                GameManager.Instance?.ShowMessage("¡Sin cargador!\nCoge uno de la mesa y mételo en la empuñadura", 1.5f);
                return;
            }
            if (!CurrentMagazine.TakeRound())
            {
                Haptic(0.1f, 0.05f);
                GameManager.Instance?.ShowMessage("¡Cargador vacío!\nCambia de cargador", 1.5f);
                return;
            }

            Transform mz = muzzle != null ? muzzle : transform;
            Vector3 end = mz.position + mz.forward * range;
            bool hitSomething = false, hitAny = false;
            Vector3 normal = -mz.forward;

            if (Physics.Raycast(mz.position, mz.forward, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Collide))
            {
                end = hit.point;
                normal = hit.normal;
                hitAny = true;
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
            if (effects != null) effects.Shot(mz, end, hitAny, normal, hitSomething);
            else if (tracer != null) StartCoroutine(ShowTracer(mz.position, end));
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

        void Haptic(float amplitude, float duration)
        {
            if (grab.firstInteractorSelecting is XRBaseInputInteractor input)
                input.SendHapticImpulse(amplitude, duration);
        }
    }
}
