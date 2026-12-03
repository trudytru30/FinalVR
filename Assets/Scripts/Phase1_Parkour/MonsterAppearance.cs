using System.Collections;
using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// El monstruo es el mismo en las dos fases pero cambia de aspecto:
    ///  - Fase 1 (pasillo): una masa de oscuridad de la que sólo se ven los ojos brillantes.
    ///  - Fase 2 (arena): al cerrarse la puerta, la oscuridad se disipa y aparece el monstruo completo.
    /// </summary>
    public class MonsterAppearance : MonoBehaviour
    {
        [Tooltip("Forma de sombra: humo oscuro + ojos + luz tenue.")]
        public GameObject shadowForm;
        [Tooltip("Modelo completo (cubos por ahora).")]
        public GameObject fullForm;
        [Tooltip("Partículas que se emiten de golpe al revelarse.")]
        public ParticleSystem revealBurst;
        public Light eyeLight;

        [Header("Ojos")]
        public Transform[] eyes;
        public float blinkInterval = 4f;

        public bool Revealed { get; private set; }

        void Start()
        {
            SetRevealed(false, instant: true);
            var gm = GameManager.Instance;
            if (gm != null) gm.PhaseChanged += OnPhaseChanged;
            if (eyes != null && eyes.Length > 0) StartCoroutine(Blink());
        }

        void OnDestroy()
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.PhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Combat && !Revealed) SetRevealed(true, instant: false);
        }

        public void SetRevealed(bool revealed, bool instant)
        {
            Revealed = revealed;
            if (revealed && !instant)
            {
                StartCoroutine(RevealRoutine());
                return;
            }
            if (shadowForm != null) shadowForm.SetActive(!revealed);
            if (fullForm != null) fullForm.SetActive(revealed);
        }

        IEnumerator RevealRoutine()
        {
            if (revealBurst != null) revealBurst.Play(true);

            // La luz de los ojos se intensifica y la sombra se disipa
            float t = 0f;
            float baseIntensity = eyeLight != null ? eyeLight.intensity : 0f;
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                if (eyeLight != null) eyeLight.intensity = Mathf.Lerp(baseIntensity, baseIntensity * 4f, t / 0.6f);
                yield return null;
            }

            if (fullForm != null) fullForm.SetActive(true);
            if (shadowForm != null)
            {
                // Dejar que el humo ya emitido se desvanezca
                foreach (var ps in shadowForm.GetComponentsInChildren<ParticleSystem>())
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (eyeLight != null) eyeLight.enabled = false;
                foreach (var e in eyes) if (e != null) e.gameObject.SetActive(false);
                yield return new WaitForSeconds(2f);
                shadowForm.SetActive(false);
            }
        }

        IEnumerator Blink()
        {
            while (!Revealed)
            {
                yield return new WaitForSeconds(blinkInterval + Random.Range(-1f, 1.5f));
                if (Revealed) yield break;
                foreach (var e in eyes) if (e != null) e.localScale = new Vector3(e.localScale.x, e.localScale.y * 0.1f, e.localScale.z);
                yield return new WaitForSeconds(0.12f);
                foreach (var e in eyes) if (e != null) e.localScale = new Vector3(e.localScale.x, e.localScale.y * 10f, e.localScale.z);
            }
        }
    }
}
