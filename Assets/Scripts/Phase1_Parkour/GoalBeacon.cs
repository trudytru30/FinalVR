using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Baliza que marca desde lejos el punto final de la fase 1: pulsa en brillo y gira.
    /// Se apaga cuando empieza el combate.
    /// </summary>
    public class GoalBeacon : MonoBehaviour
    {
        public Light beaconLight;
        public Renderer[] glowRenderers;
        public Transform spinner;
        public Color glowColor = new Color(1f, 0.75f, 0.2f);
        public float pulseSpeed = 2f;
        public float minIntensity = 1.5f;
        public float maxIntensity = 4f;

        MaterialPropertyBlock mpb;
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        void Start()
        {
            mpb = new MaterialPropertyBlock();
            if (GameManager.Instance != null)
                GameManager.Instance.PhaseChanged += p => { if (p == GamePhase.Combat) gameObject.SetActive(false); };
        }

        void Update()
        {
            float k = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            float intensity = Mathf.Lerp(minIntensity, maxIntensity, k);

            if (beaconLight != null) beaconLight.intensity = intensity * 2f;
            if (spinner != null) spinner.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);

            if (glowRenderers != null)
            {
                mpb.SetColor(EmissionId, glowColor * intensity);
                foreach (var r in glowRenderers) if (r != null) r.SetPropertyBlock(mpb);
            }
        }
    }
}
