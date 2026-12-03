using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SIIN
{
    /// <summary>
    /// Pantallas de inicio, victoria y derrota. Son paneles (Canvas en World Space) fijos en el mundo,
    /// no pegados a la cabeza (Tema 4). Los botones se pulsan apuntando con el rayo del mando y el gatillo
    /// (en el XR Interaction Simulator: tecla T), o con Enter / botón B como atajo.
    /// </summary>
    public class GameScreens : MonoBehaviour
    {
        [Header("Inicio")]
        public GameObject startPanel;
        public Button playButton;

        [Header("Fin de partida (victoria / derrota)")]
        public GameObject endPanel;
        public Image endBackground;
        public TMP_Text endTitle;
        public TMP_Text endBody;
        public Button retryButton;
        public Button menuButton;

        [Header("Colocación del panel de fin")]
        public float distance = 2f;
        public float heightOffset = -0.1f;

        public Color victoryColor = new Color(0.12f, 0.1f, 0.03f, 0.97f);
        public Color defeatColor = new Color(0.16f, 0.03f, 0.03f, 0.97f);

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (playButton != null) playButton.onClick.AddListener(gm.StartGame);
            if (retryButton != null) retryButton.onClick.AddListener(gm.Retry);
            if (menuButton != null) menuButton.onClick.AddListener(gm.BackToMenu);

            gm.PhaseChanged += OnPhaseChanged;
            gm.GameEnded += OnGameEnded;

            if (endPanel != null) endPanel.SetActive(false);
            OnPhaseChanged(gm.Phase);
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.PhaseChanged -= OnPhaseChanged;
            gm.GameEnded -= OnGameEnded;
        }

        void OnPhaseChanged(GamePhase phase)
        {
            if (startPanel != null) startPanel.SetActive(phase == GamePhase.Menu);
        }

        void OnGameEnded(bool won, string title, string body)
        {
            if (endPanel == null) return;
            if (endTitle != null)
            {
                endTitle.text = title;
                endTitle.color = won ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.35f, 0.3f);
            }
            if (endBody != null) endBody.text = body;
            if (endBackground != null) endBackground.color = won ? victoryColor : defeatColor;

            PlaceInFront(endPanel.transform);
            endPanel.SetActive(true);
        }

        /// <summary>Coloca el panel delante de la vista una sola vez (queda fijo en el mundo).</summary>
        void PlaceInFront(Transform panel)
        {
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            Transform head = rig.Head;
            Vector3 fwd = head.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            panel.position = head.position + fwd * distance + Vector3.up * heightOffset;
            panel.rotation = Quaternion.LookRotation(fwd);
        }
    }
}
