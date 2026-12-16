using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// El punto de agarre (Attach) está ajustado para la mano derecha (el objeto queda dentro del puño).
    /// Cuando se acerca la mano izquierda se refleja de lado (X), para que también encaje en ese puño.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class HandedAttach : MonoBehaviour
    {
        XRGrabInteractable grab;
        Transform attach;
        float rightX;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            attach = grab.attachTransform;
            if (attach != null) rightX = attach.localPosition.x;
        }

        void OnEnable() => grab.hoverEntered.AddListener(OnHover);
        void OnDisable() => grab.hoverEntered.RemoveListener(OnHover);

        void OnHover(HoverEnterEventArgs args)
        {
            if (attach == null || grab.isSelected) return;
            if (!(args.interactorObject is XRBaseInputInteractor hand)) return;
            bool left = hand.handedness == InteractorHandedness.Left;
            var p = attach.localPosition;
            p.x = left ? -rightX : rightX;
            attach.localPosition = p;
        }
    }
}
