using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

namespace SIIN
{
    /// <summary>
    /// Correr: multiplica la velocidad del ContinuousMoveProvider del XR Origin
    /// mientras se mantiene pulsado el joystick izquierdo.
    /// En el XR Interaction Simulator: tecla 3 con el mando izquierdo seleccionado.
    /// </summary>
    public class SprintController : MonoBehaviour
    {
        public ContinuousMoveProvider moveProvider;
        public float sprintMultiplier = 2f;
        [Tooltip("Si está activo, un clic alterna correr/andar en vez de mantener pulsado.")]
        public bool toggleMode = false;

        InputAction sprintAction;
        float baseSpeed;
        bool sprinting;

        public bool IsSprinting => sprinting;

        void Awake()
        {
            if (moveProvider == null) moveProvider = GetComponentInChildren<ContinuousMoveProvider>(true);
            if (moveProvider != null) baseSpeed = moveProvider.moveSpeed;

            sprintAction = new InputAction("Sprint", InputActionType.Button);
            sprintAction.AddBinding("<XRController>{LeftHand}/{Primary2DAxisClick}");
        }

        void OnEnable() => sprintAction.Enable();
        void OnDisable()
        {
            sprintAction.Disable();
            SetSprint(false);
        }

        void Update()
        {
            if (moveProvider == null) return;

            if (toggleMode)
            {
                if (sprintAction.WasPressedThisFrame()) SetSprint(!sprinting);
            }
            else
            {
                SetSprint(sprintAction.IsPressed());
            }
        }

        void SetSprint(bool value)
        {
            sprinting = value;
            if (moveProvider != null) moveProvider.moveSpeed = baseSpeed * (value ? sprintMultiplier : 1f);
        }
    }
}
