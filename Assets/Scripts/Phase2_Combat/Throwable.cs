using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SIIN
{
    /// <summary>
    /// Objeto del entorno que se puede coger y lanzar (piedras, antigüedades).
    /// Hace daño al chocar rápido contra algo con Health (también si golpeas con él en la mano).
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
    public class Throwable : MonoBehaviour
    {
        public float minImpactSpeed = 3f;
        public float damagePerSpeed = 4f;
        public float maxDamage = 40f;
        [Tooltip("Segundos tras soltarlo durante los que aún puede hacer daño.")]
        public float damageWindowAfterThrow = 3f;

        XRGrabInteractable grab;
        Rigidbody rb;
        Vector3 startPos;
        Quaternion startRot;
        float releasedAt = -100f;
        float lastHitTime;

        public bool IsHeld => grab != null && grab.isSelected;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
            startPos = transform.position;
            startRot = transform.rotation;
        }

        void OnEnable() => grab.selectExited.AddListener(OnReleased);
        void OnDisable() => grab.selectExited.RemoveListener(OnReleased);

        void OnReleased(SelectExitEventArgs args) => releasedAt = Time.time;

        void Update()
        {
            if (transform.position.y < -30f) ResetToStart();
        }

        public void ResetToStart()
        {
            if (IsHeld) return;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(startPos, startRot);
        }

        void OnCollisionEnter(Collision collision)
        {
            bool armed = IsHeld || Time.time - releasedAt < damageWindowAfterThrow;
            if (!armed || Time.time - lastHitTime < 0.3f) return;

            var target = collision.collider.GetComponentInParent<Health>();
            if (target == null || PlayerRig.IsPlayer(collision.collider)) return;

            float speed = collision.relativeVelocity.magnitude;
            if (speed < minImpactSpeed) return;

            lastHitTime = Time.time;
            float dmg = Mathf.Min(maxDamage, speed * damagePerSpeed * Mathf.Max(0.5f, rb.mass));
            target.TakeDamage(dmg, IsHeld ? DamageType.Melee : DamageType.Thrown);
        }
    }
}
