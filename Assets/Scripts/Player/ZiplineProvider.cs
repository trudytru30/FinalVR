using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace SIIN
{
    /// <summary>
    /// Proveedor de locomoción para la tirolina. Se integra con el sistema de locomoción de XRI 3
    /// (LocomotionMediator + XRBodyTransformer) y desactiva la gravedad mientras se va colgado.
    /// Va en el objeto "Locomotion" del XR Origin.
    /// </summary>
    public class ZiplineProvider : LocomotionProvider, IGravityController
    {
        public static ZiplineProvider Instance { get; private set; }

        [Tooltip("Distancia vertical entre el agarre y la cabeza del jugador.")]
        public float headBelowHandle = 0.45f;
        [Tooltip("Separación horizontal máxima que se conserva entre la cabeza y el asa al engancharse.")]
        public float maxHorizontalOffset = 1f;

        GravityProvider gravityProvider;
        readonly List<Behaviour> disabledProviders = new List<Behaviour>();
        Zipline currentLine;
        Vector3 horizontalOffset; // cabeza - asa (en horizontal) al engancharse

        public bool IsRiding => currentLine != null;

        // IGravityController
        public bool canProcess => isActiveAndEnabled;
        public bool gravityPaused { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            Instance = this;
        }

        void Start()
        {
            gravityProvider = FindAnyObjectByType<GravityProvider>();
        }

        public void BeginRide(Zipline line)
        {
            if (IsRiding) return;
            currentLine = line;

            // Conservar dónde estaba la cabeza respecto al asa (normalmente un poco por detrás): si la
            // pusiéramos justo debajo, las manos quedarían por delante del asa y la segunda mano no llegaría.
            horizontalOffset = Vector3.zero;
            if (mediator != null && mediator.xrOrigin != null && line != null && line.handle != null)
            {
                Vector3 d = mediator.xrOrigin.Camera.transform.position - line.handle.transform.position;
                horizontalOffset = Vector3.ClampMagnitude(new Vector3(d.x, 0f, d.z), maxHorizontalOffset);
            }

            TryStartLocomotionImmediately();
            gravityPaused = true;
            if (gravityProvider != null) gravityProvider.TryLockGravity(this, GravityOverride.ForcedOff);

            // Evitar que andar/teletransportarse interfiera mientras vamos colgados
            disabledProviders.Clear();
            var root = mediator != null ? mediator.transform.root : transform.root;
            foreach (var b in root.GetComponentsInChildren<ContinuousMoveProvider>()) Disable(b);
            foreach (var b in root.GetComponentsInChildren<TeleportationProvider>()) Disable(b);
        }

        void Disable(Behaviour b)
        {
            if (b.enabled) { b.enabled = false; disabledProviders.Add(b); }
        }

        public void EndRide()
        {
            if (!IsRiding) return;
            currentLine = null;

            gravityPaused = false;
            if (gravityProvider != null) gravityProvider.UnlockGravity(this);
            foreach (var b in disabledProviders) if (b != null) b.enabled = true;
            disabledProviders.Clear();

            TryEndLocomotion();
        }

        /// <summary>Mueve al jugador para que su cabeza quede bajo el punto <paramref name="handlePosition"/> del cable.</summary>
        public void MoveHeadUnder(Vector3 handlePosition)
        {
            if (!IsRiding || mediator == null || mediator.xrOrigin == null) return;

            Vector3 head = mediator.xrOrigin.Camera.transform.position;
            Vector3 desired = handlePosition + horizontalOffset - Vector3.up * headBelowHandle;
            TryQueueTransformation(new XROriginMovement { motion = desired - head, forceUnconstrained = true });
        }

        void OnDisable() => EndRide();

        void IGravityController.OnGroundedChanged(bool isGrounded) { }
        void IGravityController.OnGravityLockChanged(GravityOverride gravityOverride) { }

        public bool TryLockGravity(GravityOverride gravityOverride) =>
            gravityProvider != null && gravityProvider.TryLockGravity(this, gravityOverride);

        public void RemoveGravityLock()
        {
            if (gravityProvider != null) gravityProvider.UnlockGravity(this);
        }
    }
}
