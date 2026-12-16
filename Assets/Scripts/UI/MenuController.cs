using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace SIIN
{
    /// <summary>
    /// Escena del menú principal: panel fijo en el mundo con JUGAR y SALIR.
    /// Los botones se pulsan con el rayo del mando y el gatillo (o Enter como atajo).
    /// En el menú solo se puede mirar y girar: andar, saltar y teletransportarse están desactivados.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        public const string GameSceneName = "SIIN_Prototype";

        public Button playButton;
        public Button quitButton;

        InputAction confirmAction;
        bool loading;

        void Awake()
        {
            confirmAction = new InputAction("Confirm", InputActionType.Button);
            confirmAction.AddBinding("<Keyboard>/enter");
        }

        void OnEnable() => confirmAction.Enable();
        void OnDisable() => confirmAction.Disable();

        void Start()
        {
            if (playButton != null) playButton.onClick.AddListener(Play);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);

            // Solo mirar y girar
            foreach (var p in FindObjectsByType<LocomotionProvider>(FindObjectsSortMode.None))
                if (!(p is SnapTurnProvider) && !(p is ContinuousTurnProvider)) p.enabled = false;
        }

        void Update()
        {
            if (confirmAction.WasPressedThisFrame()) Play();
        }

        public void Play()
        {
            if (loading) return;
            loading = true;
            StartCoroutine(LoadGame());
        }

        IEnumerator LoadGame()
        {
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeOut();
            SceneManager.LoadScene(GameSceneName);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
