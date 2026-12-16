using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Mesa de la arena con sockets para cargadores (3). Empiezan llenos. Cuando coges uno, su hueco
    /// se vuelve a llenar al cabo de un rato, para que al acabarse la munición siempre haya cargadores en la mesa.
    /// También se puede dejar un cargador en un hueco libre: el socket lo sujeta.
    /// </summary>
    public class MagazineRack : MonoBehaviour
    {
        public Magazine magazinePrefab;
        public XRSocketInteractor[] slots;
        [Tooltip("Segundos que tarda en reaparecer un cargador en un hueco vacío.")]
        public float refillDelay = 12f;

        float[] emptySince;
        bool ready;

        IEnumerator Start()
        {
            emptySince = new float[slots.Length];
            for (int i = 0; i < slots.Length; i++) emptySince[i] = -1f;
            yield return null; // que los sockets ya estén registrados en el XRInteractionManager
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null && !slots[i].hasSelection && !Occupied(slots[i])) Spawn(slots[i]);
            ready = true;
        }

        void Update()
        {
            if (!ready) return;
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (s == null) continue;
                if (s.hasSelection || Occupied(s)) { emptySince[i] = -1f; continue; }
                if (emptySince[i] < 0f) emptySince[i] = Time.time;
                else if (Time.time - emptySince[i] > refillDelay)
                {
                    emptySince[i] = -1f;
                    Spawn(s);
                }
            }
        }

        // Hay un cargador suelto encima del hueco (no se crea otro debajo: así no se amontonan ni salen volando)
        static bool Occupied(XRSocketInteractor socket)
        {
            Vector3 p = socket.transform.position;
            foreach (var m in Magazine.All)
                if (!m.IsHeld && (m.transform.position - p).sqrMagnitude < 0.15f * 0.15f) return true;
            return false;
        }

        void Spawn(XRSocketInteractor socket)
        {
            if (magazinePrefab == null) return;
            Transform a = socket.attachTransform != null ? socket.attachTransform : socket.transform;
            var m = Instantiate(magazinePrefab, a.position, a.rotation);
            var grab = m.GetComponent<XRGrabInteractable>();
            if (socket.interactionManager != null && grab != null)
                socket.interactionManager.SelectEnter((IXRSelectInteractor)socket, (IXRSelectInteractable)grab);
        }
    }
}
