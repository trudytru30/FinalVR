using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Cargador de la pistola (como en la escena XR-Gun de referencia): es un XRGrabInteractable en la capa de
    /// interacción "Magazine". Entra en la pistola mediante el XRSocketInteractor de la empuñadura (VRBlaster).
    /// Los cargadores vacíos que quedan tirados desaparecen al rato.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class Magazine : MonoBehaviour
    {
        public static readonly List<Magazine> All = new List<Magazine>();

        public int capacity = 12;
        [Tooltip("Segundos que tarda en desaparecer un cargador vacío tirado en el suelo.")]
        public float emptyDespawnSeconds = 15f;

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

        void Awake()
        {
            Grab = GetComponent<XRGrabInteractable>();
            Body = GetComponent<Rigidbody>();
            Rounds = capacity;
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

            bool looseEmpty = !IsHeld && Rounds == 0;
            if (!looseEmpty) { emptyLooseSince = -1f; return; }
            if (emptyLooseSince < 0f) emptyLooseSince = Time.time;
            else if (Time.time - emptyLooseSince > emptyDespawnSeconds) Destroy(gameObject);
        }
    }
}
