using TMPro;
using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Interfaz siguiendo las pautas del Tema 4 (evitar textos que sigan a la cabeza):
    ///  - statusText: panel tipo "reloj" en la muñeca izquierda (hijo del mando izquierdo). Se mira cuando se necesita.
    ///  - messageText: avisos grandes que aparecen FIJOS en el mundo delante del jugador en el momento del aviso
    ///    (no le persiguen) y desaparecen solos.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        public TMP_Text statusText;
        public Transform messageRoot;
        public TMP_Text messageText;
        public Health monsterHealth;

        [Header("Colocación de los avisos")]
        public float messageDistance = 2.2f;
        public float messageHeightOffset = 0f;

        float messageUntil = -1f;
        bool messagePermanent;

        void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.MessageRequested += OnMessage;
            if (messageText != null) messageText.text = "";
        }

        void OnMessage(string text, float duration)
        {
            if (messageText == null) return;
            messageText.text = text;
            messagePermanent = duration <= 0f;
            messageUntil = Time.time + duration;
            PlaceMessageInFront();
        }

        /// <summary>Coloca el panel de avisos delante de la vista una sola vez (queda fijo en el mundo).</summary>
        void PlaceMessageInFront()
        {
            var rig = PlayerRig.Instance;
            if (rig == null || messageRoot == null) return;
            Transform head = rig.Head;

            Vector3 fwd = head.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            messageRoot.position = head.position + fwd * messageDistance + Vector3.up * messageHeightOffset;
            messageRoot.rotation = Quaternion.LookRotation(fwd);
        }

        void LateUpdate()
        {
            if (messageText != null && !messagePermanent && Time.time > messageUntil && messageText.text.Length > 0)
                messageText.text = "";

            if (statusText != null) statusText.text = BuildStatus();
        }

        string BuildStatus()
        {
            var gm = GameManager.Instance;
            var sm = ScoreManager.Instance;
            var rig = PlayerRig.Instance;

            string phase = gm == null ? "" : gm.Phase switch
            {
                GamePhase.Menu => "MENÚ",
                GamePhase.Intro => "PREPÁRATE",
                GamePhase.Parkour => "FASE 1 · HUYE",
                GamePhase.ArenaTransition => "LA ARENA",
                GamePhase.Combat => "FASE 2 · COMBATE",
                GamePhase.Victory => "VICTORIA",
                GamePhase.GameOver => "GAME OVER",
                _ => ""
            };

            string s = phase;
            if (rig != null) s += $"\nVida {rig.Health.Current:0}";
            if (sm != null)
            {
                s += $"   Pts {sm.TotalScore}\nReliquias {sm.CollectedCount}/{sm.TotalCollectibles}";
                if (gm != null && gm.Phase == GamePhase.Combat) s += $"   {sm.CombatTime:0}s";
            }
            if (monsterHealth != null && gm != null && gm.Phase == GamePhase.Combat)
                s += $"\nMonstruo {Mathf.CeilToInt(monsterHealth.Normalized * 100f)}%";

            var blaster = FindHeldBlaster();
            if (blaster != null) s += $"\nMunición {blaster.Ammo}/{blaster.maxAmmo}";
            return s;
        }

        VRBlaster cachedBlaster;
        VRBlaster FindHeldBlaster()
        {
            if (cachedBlaster == null) cachedBlaster = FindAnyObjectByType<VRBlaster>();
            return cachedBlaster;
        }
    }
}
