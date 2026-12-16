using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Cargador de la pistola (como en la escena XR-Gun de referencia): es un XRGrabInteractable en la capa de
    /// interacción "Magazine". Entra en la pistola mediante el XRSocketInteractor de la empuñadura (VRBlaster).
    /// Color: verde lleno, rojo vacío (pasando por amarillo). Un cargador vacío que no está en una mano ni en un
    /// socket desaparece al poco (se encoge y se va).
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class Magazine : MonoBehaviour
    {
        public static readonly List<Magazine> All = new List<Magazine>();

        public int capacity = 12;
        [Tooltip("Segundos que tarda en desaparecer un cargador vacío que no tiene nadie.")]
        public float emptyDespawnSeconds = 2f;
        public Color fullColor = new Color(0.2f, 0.85f, 0.25f);
        public Color halfColor = new Color(1f, 0.8f, 0.15f);
        public Color emptyColor = new Color(0.9f, 0.12f, 0.1f);

        public int Rounds { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        public Rigidbody Body { get; private set; }

        /// <summary>Pistola en la que está metido (o null).</summary>
        public VRBlaster Owner
        {
            get
            {
                foreach (var i in Grab.interactorsSelecting)
                    if (i is XRSocketInteractor s && s.GetComponentInParent<VRBlaster>() is VRBlaster b) return b;
                return null;
            }
        }
        public bool IsSeated => Owner != null;
        /// <summary>Lo sujeta una mano o un socket (mesa o pistola).</summary>
        public bool IsHeld => Grab != null && Grab.isSelected;

        float emptyLooseSince = -1f;
        Renderer[] rends;
        MaterialPropertyBlock block;
        int shownRounds = -1;
        Vector3 baseScale;

        void Awake()
        {
            Grab = GetComponent<XRGrabInteractable>();
            Body = GetComponent<Rigidbody>();
            Rounds = capacity;
            rends = GetComponentsInChildren<Renderer>(true);
            block = new MaterialPropertyBlock();
            baseScale = transform.localScale;
            UpdateColor();
        }

        void UpdateColor()
        {
            if (shownRounds == Rounds) return;
            shownRounds = Rounds;
            float t = capacity > 0 ? (float)Rounds / capacity : 0f;
            Color c = t >= 0.5f ? Color.Lerp(halfColor, fullColor, (t - 0.5f) * 2f) : Color.Lerp(emptyColor, halfColor, t * 2f);
            foreach (var r in rends)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", c);
                block.SetColor("_Color", c);
                r.SetPropertyBlock(block);
            }
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool TakeRound()
        {
            if (Rounds <= 0) return false;
            Rounds--;
            return true;
        }

        void Update()
        {
            if (transform.position.y < -30f) { Destroy(gameObject); return; }
            UpdateColor();

            bool looseEmpty = !IsHeld && Rounds == 0;
            if (!looseEmpty)
            {
                emptyLooseSince = -1f;
                transform.localScale = baseScale;
                return;
            }
            if (emptyLooseSince < 0f) emptyLooseSince = Time.time;
            float k = (Time.time - emptyLooseSince) / emptyDespawnSeconds;
            // Último medio segundo: se encoge hasta desaparecer
            float shrink = Mathf.Clamp01((1f - k) * emptyDespawnSeconds / 0.5f);
            transform.localScale = baseScale * shrink;
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
