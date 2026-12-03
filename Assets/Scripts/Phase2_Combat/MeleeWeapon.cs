using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Arma cuerpo a cuerpo (maza/espada). Va en el hijo "Hitbox" (collider trigger) del arma.
    /// El daño depende de la velocidad del golpe.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class MeleeWeapon : MonoBehaviour
    {
        public XRGrabInteractable grab;
        public float minSwingSpeed = 1.5f;
        public float baseDamage = 8f;
        public float damagePerSpeed = 6f;
        public float maxDamage = 45f;
        public float hitCooldownPerTarget = 0.5f;

        Vector3 lastPos;
        float swingSpeed;
        readonly Dictionary<Health, float> lastHit = new Dictionary<Health, float>();

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (grab == null) grab = GetComponentInParent<XRGrabInteractable>();
        }

        void Start() => lastPos = transform.position;

        void FixedUpdate()
        {
            swingSpeed = (transform.position - lastPos).magnitude / Time.fixedDeltaTime;
            lastPos = transform.position;
        }

        void OnTriggerEnter(Collider other)
        {
            if (grab == null || !grab.isSelected) return;
            if (swingSpeed < minSwingSpeed || PlayerRig.IsPlayer(other)) return;

            var target = other.GetComponentInParent<Health>();
            if (target == null) return;
            if (lastHit.TryGetValue(target, out float t) && Time.time - t < hitCooldownPerTarget) return;
            lastHit[target] = Time.time;

            float dmg = Mathf.Min(maxDamage, baseDamage + swingSpeed * damagePerSpeed);
            target.TakeDamage(dmg, DamageType.Melee);

            if (grab.firstInteractorSelecting is XRBaseInputInteractor input)
                input.SendHapticImpulse(0.8f, 0.12f);
        }
    }
}
