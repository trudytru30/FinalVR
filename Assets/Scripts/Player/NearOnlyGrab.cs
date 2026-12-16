using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Los objetos se cogen solo en "near" (con la mano, de cerca), no con el rayo lejano.
    /// Filtro de hover y selección: la mano tiene que estar a menos de <see cref="maxDistance"/> del objeto.
    /// Los sockets (mesa, atril) no se ven afectados. El rayo sigue sirviendo para los menús.
    /// Además, mientras el objeto está en la mano sus colliders pasan a la capa "Held": el rayo de teletransporte
    /// la ignora (si no, chocaba con lo que llevas y no te dejaba teletransportarte) y no empuja al jugador.
    /// </summary>
    [DisallowMultipleComponent]
    public class NearOnlyGrab : MonoBehaviour, IXRHoverFilter, IXRSelectFilter
    {
        [Tooltip("Distancia máxima entre la mano y el objeto para poder cogerlo.")]
        public float maxDistance = 0.3f;

        XRBaseInteractable interactable;
        Collider[] cols;
        readonly Dictionary<GameObject, int> savedLayers = new Dictionary<GameObject, int>();
        bool heldLayer;

        public bool canProcess => isActiveAndEnabled;

        void Awake()
        {
            interactable = GetComponent<XRBaseInteractable>();
            cols = GetComponentsInChildren<Collider>(true);
        }

        void OnEnable()
        {
            if (interactable == null) return;
            interactable.hoverFilters.Add(this);
            interactable.selectFilters.Add(this);
            interactable.selectEntered.AddListener(OnSelectChanged);
            interactable.selectExited.AddListener(OnSelectChanged);
        }

        void OnDisable()
        {
            if (interactable == null) return;
            interactable.hoverFilters.Remove(this);
            interactable.selectFilters.Remove(this);
            interactable.selectEntered.RemoveListener(OnSelectChanged);
            interactable.selectExited.RemoveListener(OnSelectChanged);
            SetHeldLayer(false);
        }

        void OnSelectChanged(BaseInteractionEventArgs _)
        {
            if (!(interactable is XRGrabInteractable)) return; // presas, asa: no hace falta
            bool inHand = false;
            foreach (var i in interactable.interactorsSelecting)
                if (!(i is XRSocketInteractor)) { inHand = true; break; }
            SetHeldLayer(inHand);
        }

        void SetHeldLayer(bool on)
        {
            if (on == heldLayer) return;
            int held = LayerMask.NameToLayer("Held");
            if (held < 0) return;
            heldLayer = on;
            if (on)
            {
                savedLayers.Clear();
                foreach (var c in cols)
                    // Los triggers (socket del cargador, hitbox de la maza) se quedan en su capa
                    if (c != null && !c.isTrigger && !savedLayers.ContainsKey(c.gameObject))
                    {
                        savedLayers[c.gameObject] = c.gameObject.layer;
                        c.gameObject.layer = held;
                    }
            }
            else
            {
                foreach (var kv in savedLayers) if (kv.Key != null) kv.Key.layer = kv.Value;
                savedLayers.Clear();
            }
        }

        public bool Process(IXRHoverInteractor interactor, IXRHoverInteractable target) => IsNear(interactor);
        public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable target) => IsNear(interactor);

        bool IsNear(IXRInteractor interactor)
        {
            if (interactor is XRSocketInteractor) return true;
            // Lo que ya tienes en la mano no se suelta por alejarse (p. ej. al teletransportarte o girar rápido)
            if (interactor is IXRSelectInteractor sel && sel.IsSelecting((IXRSelectInteractable)interactable)) return true;
            Vector3 hand = interactor.GetAttachTransform(interactable).position;
            float best = float.MaxValue;
            foreach (var c in cols)
            {
                if (c == null || !c.enabled || c.isTrigger) continue;
                best = Mathf.Min(best, Vector3.Distance(hand, c.ClosestPoint(hand)));
            }
            if (best == float.MaxValue) best = Vector3.Distance(hand, transform.position);
            return best <= maxDistance;
        }
    }
}
