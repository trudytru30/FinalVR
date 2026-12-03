using Unity.XR.CoreUtils;
using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Va en la raíz del XR Origin. Punto de acceso único al jugador (cabeza, vida, teletransporte por respawn).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class PlayerRig : MonoBehaviour
    {
        public static PlayerRig Instance { get; private set; }

        public XROrigin Origin { get; private set; }
        public Health Health { get; private set; }
        public Transform Head => Origin != null && Origin.Camera != null ? Origin.Camera.transform : transform;

        /// <summary>Posición de los pies (bajo la cabeza, a la altura del origen).</summary>
        public Vector3 FeetPosition
        {
            get
            {
                var h = Head.position;
                return new Vector3(h.x, transform.position.y, h.z);
            }
        }

        CharacterController characterController;

        void Awake()
        {
            Instance = this;
            Origin = GetComponent<XROrigin>();
            Health = GetComponent<Health>();
            characterController = GetComponent<CharacterController>();
        }

        /// <summary>Si un collider pertenece al jugador (cuerpo, hitbox o manos).</summary>
        public static bool IsPlayer(Component c) => c != null && c.GetComponentInParent<PlayerRig>() != null;

        /// <summary>Coloca los pies del jugador en <paramref name="feetTarget"/> mirando hacia <paramref name="forward"/>.</summary>
        public void TeleportTo(Vector3 feetTarget, Vector3 forward)
        {
            if (characterController != null) characterController.enabled = false;

            if (Origin != null && forward.sqrMagnitude > 0.001f)
                Origin.MatchOriginUpCameraForward(Vector3.up, forward.normalized);

            Vector3 feet = FeetPosition;
            transform.position += feetTarget - feet;

            Physics.SyncTransforms();
            if (characterController != null) characterController.enabled = true;
        }
    }
}
