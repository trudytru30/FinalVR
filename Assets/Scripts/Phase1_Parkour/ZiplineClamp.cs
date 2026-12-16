using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Pinzas de la tirolina. Empiezan colocadas en el atril (XRSocketInteractor).
    /// El jugador las coge del atril y las sube al cable: al acercarlas al inicio de la tirolina se enganchan,
    /// se convierten en el asa de la tirolina y el viaje empieza con la mano que las llevaba (a partir de ahí, uso normal).
    /// Si se caen al suelo, vuelven solas al atril.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class ZiplineClamp : MonoBehaviour
    {
        public Zipline zipline;
        [Tooltip("Socket del atril donde descansan las pinzas.")]
        public XRSocketInteractor homeSocket;
        [Tooltip("Distancia al inicio del cable a la que se enganchan.")]
        public float hookDistance = 0.5f;
        [Tooltip("Segundos tiradas en el suelo antes de volver al atril.")]
        public float returnDelay = 3f;

        XRGrabInteractable grab;
        Rigidbody rb;
        float looseSince = -1f;
        bool hintShown;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
        }

        void Update()
        {
            if (zipline == null) return;

            var holder = HandHolding();
            if (holder != null)
            {
                looseSince = -1f;
                if (!hintShown) { hintShown = true; GameManager.Instance?.ShowMessage("Sube las pinzas al cable", 2f); }
                if (!zipline.Hooked && Vector3.Distance(transform.position, zipline.startPoint.position) < hookDistance)
                    HookOnCable(holder);
                return;
            }

            // Ni en la mano ni en el atril: al rato vuelve al atril
            bool inSocket = homeSocket != null && homeSocket.hasSelection && homeSocket.firstInteractableSelected == (IXRSelectInteractable)grab;
            if (inSocket || homeSocket == null) { looseSince = -1f; return; }
            if (looseSince < 0f) looseSince = Time.time;
            else if (Time.time - looseSince > returnDelay) ReturnHome();
        }

        IXRSelectInteractor HandHolding()
        {
            foreach (var i in grab.interactorsSelecting)
                if (!(i is XRSocketInteractor)) return i;
            return null;
        }

        void HookOnCable(IXRSelectInteractor hand)
        {
            var manager = grab.interactionManager;
            if (manager != null) manager.SelectExit(hand, (IXRSelectInteractable)grab);
            gameObject.SetActive(false); // a partir de aquí se usa el asa del cable
            zipline.Hook(hand);
            GameManager.Instance?.ShowMessage("¡Pinzas enganchadas!", 1.2f);
        }

        void ReturnHome()
        {
            looseSince = -1f;
            Transform attach = homeSocket.attachTransform != null ? homeSocket.attachTransform : homeSocket.transform;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(attach.position, attach.rotation);
            if (grab.interactionManager != null && homeSocket.CanSelect((IXRSelectInteractable)grab))
                grab.interactionManager.SelectEnter((IXRSelectInteractor)homeSocket, (IXRSelectInteractable)grab);
        }
    }
}
