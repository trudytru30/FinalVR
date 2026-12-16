using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Cargador de la pistola. Se coge con la mano y se mete acercándolo a la culata del arma (VRBlaster).
    /// Mientras está dentro no se puede coger: se saca con el botón B de la mano que sujeta la pistola.
    /// Los cargadores vacíos que quedan tirados desaparecen al rato.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class Magazine : MonoBehaviour
    {
        public static readonly List<Magazine> All = new List<Magazine>();

        public int capacity = 12;
        [Tooltip("Longitud del cargador desde su base (pivote) hasta la punta, en metros.")]
        public float length = 0.098f;
        [Tooltip("Segundos que tarda en desaparecer un cargador vacío tirado en el suelo.")]
        public float emptyDespawnSeconds = 15f;
        [Tooltip("Si se asigna, empieza metido en esta pistola.")]
        public VRBlaster startIn;

        public int Rounds { get; private set; }
        public VRBlaster Owner { get; private set; }
        public bool IsSeated => Owner != null;
        public bool IsHeld => grab != null && grab.enabled && grab.isSelected;
        /// <summary>Momento en que se sacó de un arma (para no volver a meterlo solo justo después).</summary>
        public float EjectTime { get; private set; } = -10f;
        public Vector3 Bottom => transform.position;
        public Vector3 Top => transform.position + transform.up * length;

        XRGrabInteractable grab;
        Rigidbody rb;
        Collider[] cols;
        float emptyLooseSince = -1f;
        bool resting;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
            cols = GetComponentsInChildren<Collider>(true);
            Rounds = capacity;
        }

        void OnEnable()
        {
            All.Add(this);
            grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            All.Remove(this);
            grab.selectExited.RemoveListener(OnReleased);
        }

        void Start()
        {
            if (startIn != null) startIn.Insert(this);
        }

        /// <summary>Lo deja quieto (cinemático) hasta que alguien lo coja; lo usan las cajas de munición.</summary>
        public void SetResting()
        {
            resting = true;
            rb.isKinematic = true;
        }

        void OnReleased(SelectExitEventArgs args)
        {
            // Al soltarlo cae con normalidad aunque estuviera quieto sobre la caja
            if (IsSeated || grab.isSelected) return;
            resting = false;
            rb.isKinematic = false;
            rb.useGravity = true;
        }

        public bool TakeRound()
        {
            if (Rounds <= 0) return false;
            Rounds--;
            return true;
        }

        internal void Seat(VRBlaster gun, Transform well)
        {
            // Si alguna mano lo sujeta, la suelta: el cargador pasa a la pistola
            if (grab.isSelected && grab.interactionManager != null)
            {
                var holders = new List<IXRSelectInteractor>(grab.interactorsSelecting);
                foreach (var h in holders) grab.interactionManager.SelectExit(h, (IXRSelectInteractable)grab);
            }

            Owner = gun;
            resting = false;
            grab.enabled = false;
            foreach (var c in cols) if (c != null) c.enabled = false;
            rb.isKinematic = true;
            transform.SetParent(well, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        internal void Release(Vector3 velocity)
        {
            Owner = null;
            transform.SetParent(null, true);
            foreach (var c in cols) if (c != null) c.enabled = true;
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.linearVelocity = velocity;
            grab.enabled = true;
            EjectTime = Time.time;
        }

        void Update()
        {
            if (transform.position.y < -30f) { Destroy(gameObject); return; }

            bool looseEmpty = !IsSeated && !IsHeld && !resting && Rounds == 0;
            if (!looseEmpty) { emptyLooseSince = -1f; return; }
            if (emptyLooseSince < 0f) emptyLooseSince = Time.time;
            else if (Time.time - emptyLooseSince > emptyDespawnSeconds) Destroy(gameObject);
        }
    }
}
