using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SIIN
{
    public enum GamePhase { Menu, Intro, Parkour, ArenaTransition, Combat, Victory, GameOver }

    /// <summary>
    /// Máquina de estados del juego:
    /// Menú de inicio → Intro → Parkour (fase 1) → Transición a la arena → Combate (fase 2) → Victoria / Game Over.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>Si es true, al recargar la escena se salta el menú de inicio (botón "Reintentar").</summary>
        static bool skipMenuOnNextLoad;

        [Header("Referencias")]
        public MonsterChaser monsterChaser;
        public MonsterCombatAI monsterCombat;
        public ArenaDoor arenaDoor;

        [Header("Tiempos")]
        public float introDuration = 4f;
        [Tooltip("Espera tras entrar el monstruo antes de cerrar la puerta.")]
        public float doorCloseDelay = 0.5f;

        public GamePhase Phase { get; private set; } = GamePhase.Menu;
        public event Action<GamePhase> PhaseChanged;
        /// <summary>(texto, duración en segundos; 0 = permanente)</summary>
        public event Action<string, float> MessageRequested;
        /// <summary>Fin de partida: (victoria, título, detalle).</summary>
        public event Action<bool, string, string> GameEnded;

        InputAction confirmAction;
        bool loading;

        void Awake()
        {
            Instance = this;

            // Atajo de teclado / mando además de los botones de la interfaz:
            // Enter, o el botón B del mando derecho (en el simulador: tecla 2 con el mando derecho).
            // No se usa R porque en el XR Interaction Simulator es "Reset".
            confirmAction = new InputAction("Confirm", InputActionType.Button);
            confirmAction.AddBinding("<Keyboard>/enter");
            confirmAction.AddBinding("<XRController>{RightHand}/secondaryButton");
        }

        void OnEnable() => confirmAction.Enable();
        void OnDisable() => confirmAction.Disable();

        void Start()
        {
            if (PlayerRig.Instance != null && PlayerRig.Instance.Health != null)
                PlayerRig.Instance.Health.Died += () => OnPlayerDied("Has muerto");

            if (monsterCombat != null)
            {
                monsterCombat.enabled = false;
                var mh = monsterCombat.GetComponent<Health>();
                if (mh != null) mh.Died += OnMonsterDefeated;
            }

            if (skipMenuOnNextLoad)
            {
                skipMenuOnNextLoad = false;
                StartGame();
            }
            else
            {
                SetPhase(GamePhase.Menu);
            }
        }

        void Update()
        {
            if (!confirmAction.WasPressedThisFrame()) return;
            if (Phase == GamePhase.Menu) StartGame();
            else if (Phase == GamePhase.Victory || Phase == GamePhase.GameOver) Retry();
        }

        // ---------- Menú ----------

        /// <summary>Botón "Jugar" del menú de inicio.</summary>
        public void StartGame()
        {
            if (Phase != GamePhase.Menu) return;
            StartCoroutine(IntroRoutine());
        }

        /// <summary>Botón "Reintentar": recarga la escena y empieza directamente a jugar.</summary>
        public void Retry() => Reload(skipMenu: true);

        /// <summary>Botón "Menú": recarga la escena y vuelve a la pantalla de inicio.</summary>
        public void BackToMenu() => Reload(skipMenu: false);

        void Reload(bool skipMenu)
        {
            if (loading) return;
            loading = true;
            skipMenuOnNextLoad = skipMenu;
            StartCoroutine(ReloadRoutine());
        }

        IEnumerator ReloadRoutine()
        {
            if (ScreenFader.Instance != null) yield return ScreenFader.Instance.FadeOut();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        IEnumerator IntroRoutine()
        {
            SetPhase(GamePhase.Intro);
            ShowMessage("¡Un monstruo te persigue!\nCorre hacia la luz", introDuration);
            yield return new WaitForSeconds(introDuration);

            SetPhase(GamePhase.Parkour);
            ScoreManager.Instance?.BeginParkour();
            if (monsterChaser != null) monsterChaser.StartChase();
        }

        // ---------- Fase 1 ----------

        public void OnPlayerCaught()
        {
            if (Phase != GamePhase.Parkour) return;
            OnPlayerDied("El monstruo te ha atrapado");
        }

        public void OnPlayerEnteredArena()
        {
            if (Phase != GamePhase.Parkour) return;
            StartCoroutine(ArenaTransitionRoutine());
        }

        IEnumerator ArenaTransitionRoutine()
        {
            SetPhase(GamePhase.ArenaTransition);
            ScoreManager.Instance?.EndParkour();
            ShowMessage("¡Coge un arma!\nEl monstruo viene...", 4f);

            if (monsterChaser != null)
            {
                monsterChaser.killOnCatch = false;
                monsterChaser.rushToEnd = true; // que no tengamos que esperarle mucho
                yield return new WaitUntil(() => monsterChaser.ReachedEnd);
            }

            yield return new WaitForSeconds(doorCloseDelay);

            if (arenaDoor != null)
            {
                arenaDoor.Close();
                yield return new WaitUntil(() => arenaDoor.IsClosed);
            }

            if (monsterChaser != null) monsterChaser.StopChase();

            SetPhase(GamePhase.Combat); // MonsterAppearance revela aquí al monstruo completo
            ScoreManager.Instance?.BeginCombat();
            ShowMessage("¡LUCHA!", 2f);
            if (monsterCombat != null) monsterCombat.BeginCombat();
        }

        // ---------- Fase 2 / final ----------

        void OnMonsterDefeated()
        {
            if (Phase != GamePhase.Combat) return;
            ScoreManager.Instance?.EndCombat(true);
            SetPhase(GamePhase.Victory);

            var s = ScoreManager.Instance;
            GameEnded?.Invoke(true, "¡VICTORIA!", s != null ? s.BuildSummary() : "");
        }

        public void OnPlayerDied(string reason)
        {
            if (Phase == GamePhase.GameOver || Phase == GamePhase.Victory || Phase == GamePhase.Menu) return;
            Debug.Log($"[SIIN] Derrota: {reason} (pies {PlayerRig.Instance?.FeetPosition})");
            SetPhase(GamePhase.GameOver);

            if (monsterChaser != null) monsterChaser.StopChase();
            if (monsterCombat != null) monsterCombat.StopCombat();

            var s = ScoreManager.Instance;
            string detail = reason;
            if (s != null) detail += $"\n\nReliquias {s.CollectedCount}/{s.TotalCollectibles}   ·   Puntos {s.TotalScore}";
            GameEnded?.Invoke(false, "HAS PERDIDO", detail);
        }

        // ---------- Utilidades ----------

        void SetPhase(GamePhase p)
        {
            Phase = p;
            PhaseChanged?.Invoke(p);
        }

        public void ShowMessage(string text, float duration) => MessageRequested?.Invoke(text, duration);
    }
}
