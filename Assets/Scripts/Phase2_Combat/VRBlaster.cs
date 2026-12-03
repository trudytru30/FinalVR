using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Arma de disparo hitscan (raycast) con munición limitada.
    /// Se dispara con el gatillo (Activate) mientras está cogida. Se recarga tocando una caja de munición.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class VRBlaster : MonoBehaviour
    {
        public Transform muzzle;
        public LineRenderer tracer;
        public float damage = 12f;
        public float range = 60f;
        public float fireInterval = 0.25f;
        public int maxAmmo = 12;
        public LayerMask hitMask = ~(1 << 2); // todo menos Ignore Raycast

        public int Ammo { get; private set; }

        XRGrabInteractable grab;
        float nextFire;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            Ammo = maxAmmo;
            if (tracer != null) tracer.enabled = false;
        }

        void OnEnable() => grab.activated.AddListener(OnActivated);
        void OnDisable() => grab.activated.RemoveListener(OnActivated);

        void OnActivated(ActivateEventArgs args) => Fire();

        public void Refill() => Ammo = maxAmmo;

        public void Fire()
        {
            if (Time.time < nextFire) return;
            nextFire = Time.time + fireInterval;

            if (Ammo <= 0)
            {
                Haptic(0.1f, 0.05f);
                GameManager.Instance?.ShowMessage("¡Sin munición! Busca una caja", 1.5f);
                return;
            }
            Ammo--;

            Transform m = muzzle != null ? muzzle : transform;
            Vector3 end = m.position + m.forward * range;
            bool hitSomething = false;

            if (Physics.Raycast(m.position, m.forward, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Collide))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<Health>();
                if (target != null && !PlayerRig.IsPlayer(hit.collider))
                {
                    target.TakeDamage(damage, DamageType.Bullet);
                    hitSomething = true;
                }

                if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                    hit.rigidbody.AddForceAtPosition(m.forward * 4f, hit.point, ForceMode.Impulse);
            }

            ScoreManager.Instance?.RegisterShot(hitSomething);
            Haptic(0.5f, 0.08f);
            if (tracer != null) StartCoroutine(ShowTracer(m.position, end));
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

        void Haptic(float amplitude, float duration)
        {
            if (grab.firstInteractorSelecting is XRBaseInputInteractor input)
                input.SendHapticImpulse(amplitude, duration);
        }
    }
}
