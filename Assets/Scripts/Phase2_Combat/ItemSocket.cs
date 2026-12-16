using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Socket de la mesa de la arena que solo acepta un tipo de objeto:
    /// el hueco de la pistola solo admite la pistola y los de cargadores solo cargadores.
    /// </summary>
    public class ItemSocket : XRSocketInteractor
    {
        public enum Accepts { Pistola, Cargador, Maza }
        public Accepts accepts = Accepts.Cargador;

        public override bool CanHover(IXRHoverInteractable interactable) =>
            base.CanHover(interactable) && Matches(interactable.transform);

        public override bool CanSelect(IXRSelectInteractable interactable) =>
            base.CanSelect(interactable) && Matches(interactable.transform);

        bool Matches(Transform t)
        {
            switch (accepts)
            {
                case Accepts.Pistola: return t.GetComponent<VRBlaster>() != null;
                case Accepts.Maza: return t.GetComponentInChildren<MeleeWeapon>() != null;
                default:
                    var m = t.GetComponent<Magazine>();
                    return m != null && !m.IsSeated;
            }
        }
    }
}
