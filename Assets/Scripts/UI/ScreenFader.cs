using System.Collections;
using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Fundido a negro delante de la cámara (Tema 5: fundidos en vez de cortes bruscos).
    /// Es un quad negro transparente hijo de la cámara; al empezar la escena hace un fundido desde negro.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        public float fadeDuration = 0.6f;
        [Tooltip("Empezar en negro y aclarar al cargar la escena.")]
        public bool fadeInOnStart = true;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        Renderer rend;
        MaterialPropertyBlock mpb;
        float alpha;

        public float Alpha => alpha;

        void Awake()
        {
            Instance = this;
            rend = GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
            SetAlpha(fadeInOnStart ? 1f : 0f);
        }

        void Start()
        {
            if (fadeInOnStart) StartCoroutine(FadeIn());
        }

        public IEnumerator FadeOut() => FadeTo(1f);
        public IEnumerator FadeIn() => FadeTo(0f);

        public IEnumerator FadeTo(float target)
        {
            float start = alpha;
            for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
            {
                SetAlpha(Mathf.Lerp(start, target, t / fadeDuration));
                yield return null;
            }
            SetAlpha(target);
        }

        public void SetAlpha(float a)
        {
            alpha = Mathf.Clamp01(a);
            var c = new Color(0f, 0f, 0f, alpha);
            mpb.SetColor(BaseColorId, c);
            mpb.SetColor(ColorId, c);
            rend.SetPropertyBlock(mpb);
            rend.enabled = alpha > 0.001f;
        }
    }
}
