using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Mano (guante) que sustituye al modelo del mando. Usa el asset "Free VR Hands" (PolyOne), que trae las dos
    /// manos en una sola malla: en cada mando se deja visible sólo su mano (el hueso de la otra se escala a 0).
    ///  - Grip (agarrar): cierran corazón, anular, meñique y pulgar.
    ///  - Gatillo (activar / disparar): cierra el índice.
    ///  - Mientras se tiene algo agarrado la mano queda cerrada (también en modo Toggle).
    /// </summary>
    [DefaultExecutionOrder(500)]
    public class HandVisual : MonoBehaviour
    {
        public bool isLeft;
        [Tooltip("Interactor del mando (de él se leen el grip y el gatillo).")]
        public XRBaseInputInteractor interactor;
        [Tooltip("Instancia del prefab de manos (hija de este objeto).")]
        public Transform model;

        [Header("Colocación respecto al mando")]
        public float scale = 0.85f;
        [Tooltip("Dónde queda la muñeca, en coordenadas locales del mando.")]
        public Vector3 wristPosition = new Vector3(0f, -0.03f, -0.1f);
        [Tooltip("Inclinación extra de la mano (X > 0 = dedos hacia abajo).")]
        public Vector3 handEuler = new Vector3(15f, 0f, 0f);

        [Header("Dedos")]
        public float fingerCurl = 75f;   // grados por falange
        public float thumbCurl = 60f;
        public float curlSpeed = 14f;

        public float Grip { get; private set; }
        public float Trigger { get; private set; }

        struct Bone { public Transform t; public Quaternion rest; public float angle; public Vector3 axis; }
        readonly List<Bone> gripBones = new List<Bone>();
        readonly List<Bone> indexBones = new List<Bone>();

        void Awake()
        {
            if (model == null) { enabled = false; return; }

            var animator = model.GetComponentInChildren<Animator>();
            if (animator != null) animator.enabled = false; // la animación idle pisaría los dedos

            string side = isLeft ? "Left" : "Right";
            string other = isLeft ? "Right" : "Left";
            Transform wrist = Find(model, "J_" + side);
            Transform otherWrist = Find(model, "J_" + other);
            if (otherWrist != null) otherWrist.localScale = Vector3.zero; // ocultar la otra mano

            // Medir la mano en reposo (en el espacio del modelo) para no depender de cómo venga girada:
            //  F = dirección de los dedos, T = hacia el pulgar, P = hacia donde mira la palma.
            model.localScale = Vector3.one * scale;
            model.localRotation = Quaternion.identity;
            model.localPosition = Vector3.zero;
            Transform middle1 = Find(model, $"J_{side}_HandMiddle1");
            Transform index1 = Find(model, $"J_{side}_HandIndex1");
            Transform pinky1 = Find(model, $"J_{side}_HandPinky1");
            if (wrist == null || middle1 == null || index1 == null || pinky1 == null) { enabled = false; return; }

            Vector3 F = (model.InverseTransformPoint(middle1.position) - model.InverseTransformPoint(wrist.position)).normalized;
            Vector3 T = model.InverseTransformPoint(index1.position) - model.InverseTransformPoint(pinky1.position);
            T = Vector3.ProjectOnPlane(T, F).normalized;
            Vector3 P = Vector3.Cross(F, T) * (isLeft ? -1f : 1f);

            // Pose deseada en el mando: dedos hacia delante (+Z), palma hacia dentro (mano dcha. -X, izq. +X),
            // dorso hacia fuera, como al sujetar el mando. handEuler permite inclinarla un poco.
            Vector3 palmCtrl = isLeft ? Vector3.right : Vector3.left;
            Quaternion modelFrame = Quaternion.LookRotation(F, -P);
            Quaternion ctrlFrame = Quaternion.Euler(handEuler) * Quaternion.LookRotation(Vector3.forward, -palmCtrl);
            model.localRotation = ctrlFrame * Quaternion.Inverse(modelFrame);
            Vector3 wristLocal = transform.InverseTransformPoint(wrist.position);
            model.localPosition = wristPosition - wristLocal;

            // Eje de flexión en mundo: girar los dedos hacia la palma
            Vector3 Fw = model.TransformDirection(F), Pw = model.TransformDirection(P);
            Vector3 curlAxis = Vector3.Cross(Fw, Pw).normalized;

            foreach (var finger in new[] { "Middle", "Ring", "Pinky" })
                for (int i = 1; i <= 3; i++) Add(gripBones, $"J_{side}_Hand{finger}{i}", fingerCurl, curlAxis);
            for (int i = 1; i <= 3; i++) Add(indexBones, $"J_{side}_HandIndex{i}", fingerCurl, curlAxis);

            Transform thumb2 = Find(model, $"J_{side}_HandThumb2");
            Transform thumb4 = Find(model, $"J_{side}_HandThumb4");
            if (thumb2 != null && thumb4 != null)
            {
                Vector3 thumbDir = (thumb4.position - thumb2.position).normalized;
                Vector3 thumbAxis = Vector3.Cross(thumbDir, Pw).normalized;
                for (int i = 2; i <= 3; i++) Add(gripBones, $"J_{side}_HandThumb{i}", thumbCurl, thumbAxis);
            }
        }

        void Add(List<Bone> list, string name, float angle, Vector3 worldAxis)
        {
            var t = Find(model, name);
            if (t == null) return;
            Vector3 localAxis = Quaternion.Inverse(t.rotation) * worldAxis; // eje en el espacio propio del hueso
            list.Add(new Bone { t = t, rest = t.localRotation, angle = angle, axis = localAxis });
        }

        void LateUpdate()
        {
            float grip = 0f, trigger = 0f;
            if (interactor != null)
            {
                grip = interactor.selectInput.ReadValue();
                trigger = interactor.activateInput.ReadValue();
                if (interactor.hasSelection) grip = 1f;
            }
            float k = 1f - Mathf.Exp(-curlSpeed * Time.deltaTime);
            Grip = Mathf.Lerp(Grip, grip, k);
            Trigger = Mathf.Lerp(Trigger, Mathf.Max(trigger, Grip * 0.6f), k);

            Apply(gripBones, Grip);
            Apply(indexBones, Trigger);
        }

        static void Apply(List<Bone> bones, float amount)
        {
            // Cada falange se dobla hacia la palma sobre su eje medido al empezar
            foreach (var b in bones)
                b.t.localRotation = b.rest * Quaternion.AngleAxis(b.angle * amount, b.axis);
        }

        static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
