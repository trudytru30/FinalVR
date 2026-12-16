using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    /// <summary>
    /// Tirolina: el asa (XRSimpleInteractable en modo de selección MÚLTIPLE) tiene dos pinzas,
    /// una para cada mano. Para lanzarse hay que agarrar las dos (handsToStart); durante el viaje
    /// sólo se cae si se sueltan TODAS. Al llegar al final suelta automáticamente.
    /// </summary>
    public class Zipline : MonoBehaviour
    {
        public Transform startPoint;
        public Transform endPoint;
        public XRSimpleInteractable handle;
        public LineRenderer cable;
        [Tooltip("Pinzas (puntos de agarre) del asa; sólo visuales/informativas.")]
        public Transform[] grips;

        public float speed = 9f;
        public float acceleration = 6f;
        public float handleResetDelay = 2f;
        [Tooltip("Distancia máxima cabeza-asa para empezar el viaje.")]
        public float maxStartDistance = 1.6f;
        [Tooltip("Si está activo, el asa no aparece en el cable hasta que se enganchan las pinzas del atril (ZiplineClamp).")]
        public bool requireClamp = true;
        [Tooltip("Manos que tienen que estar agarrando el asa para lanzarse (2 = una en cada pinza).")]
        [Range(1, 2)] public int handsToStart = 2;

        /// <summary>Las pinzas ya están enganchadas en el cable (el asa se puede usar).</summary>
        public bool Hooked { get; private set; }

        float t;            // 0..1 a lo largo del cable
        float currentSpeed;
        readonly List<IXRSelectInteractor> riders = new List<IXRSelectInteractor>();
        bool riding;

        public bool IsRiding => riding;
        public int HandsOnHandle => riders.Count;
        public float Progress => t;

        void Awake()
        {
            // Varias manos a la vez sobre el asa (sin que la segunda "robe" el agarre a la primera)
            if (handle != null) handle.selectMode = InteractableSelectMode.Multiple;
        }

        void OnEnable()
        {
            if (handle != null)
            {
                handle.selectEntered.AddListener(OnGrab);
                handle.selectExited.AddListener(OnRelease);
            }
        }

        void OnDisable()
        {
            if (handle != null)
            {
                handle.selectEntered.RemoveListener(OnGrab);
                handle.selectExited.RemoveListener(OnRelease);
            }
        }

        void Start()
        {
            if (cable != null && startPoint != null && endPoint != null)
            {
                cable.positionCount = 2;
                cable.useWorldSpace = true;
                cable.SetPosition(0, startPoint.position + Vector3.up * 0.1f);
                cable.SetPosition(1, endPoint.position + Vector3.up * 0.1f);
            }
            ResetHandle();
            Hooked = !requireClamp;
            SetHandleAvailable(Hooked);
        }

        /// <summary>Engancha las pinzas en el cable: aparece el asa y, si se indica, la mano la agarra ya.</summary>
        public void Hook(IXRSelectInteractor hand)
        {
            if (Hooked) return;
            Hooked = true;
            ResetHandle();
            SetHandleAvailable(true);
            if (hand != null && handle.interactionManager != null && hand.isSelectActive)
                handle.interactionManager.SelectEnter(hand, (IXRSelectInteractable)handle);
        }

        void SetHandleAvailable(bool available)
        {
            if (handle == null) return;
            handle.enabled = available;
            foreach (var r in handle.GetComponentsInChildren<Renderer>(true)) r.enabled = available;
            foreach (var c in handle.GetComponentsInChildren<Collider>(true)) c.enabled = available;
        }

        void OnGrab(SelectEnterEventArgs args)
        {
            if (!riders.Contains(args.interactorObject)) riders.Add(args.interactorObject);
            if (riding || ZiplineProvider.Instance == null) return;
            if (t >= 1f) return; // asa todavía al final del cable
            // Con el rayo lejano también se puede "seleccionar": exigimos estar junto al asa
            var rig = PlayerRig.Instance;
            if (rig != null && Vector3.Distance(rig.Head.position, handle.transform.position) > maxStartDistance) return;

            // Hay que agarrar el asa con las dos manos (una en cada pinza) para lanzarse
            if (riders.Count < handsToStart)
            {
                GameManager.Instance?.ShowMessage("¡Agarra el asa con las dos manos!", 1.5f);
                return;
            }

            riding = true;
            currentSpeed = 0f;
            ZiplineProvider.Instance.BeginRide(this);
        }

        void OnRelease(SelectExitEventArgs args)
        {
            riders.Remove(args.interactorObject);
            if (riding && riders.Count == 0) StopRide();
        }

        void Update()
        {
            if (!riding) return;

            float length = Vector3.Distance(startPoint.position, endPoint.position);
            currentSpeed = Mathf.MoveTowards(currentSpeed, speed, acceleration * Time.deltaTime);
            t = Mathf.Min(1f, t + currentSpeed * Time.deltaTime / Mathf.Max(0.01f, length));

            Vector3 p = Vector3.Lerp(startPoint.position, endPoint.position, t);
            handle.transform.position = p;
            ZiplineProvider.Instance.MoveHeadUnder(p);

            if (t >= 1f)
            {
                // Soltar automáticamente todas las manos al final del cable
                StopRide();
                var manager = handle.interactionManager;
                if (manager != null)
                    foreach (var r in riders.ToArray())
                        manager.SelectExit(r, (IXRSelectInteractable)handle);
                riders.Clear();
            }
        }

        void StopRide()
        {
            if (!riding) return;
            riding = false;
            if (ZiplineProvider.Instance != null) ZiplineProvider.Instance.EndRide();
            StartCoroutine(ResetHandleLater());
        }

        IEnumerator ResetHandleLater()
        {
            yield return new WaitForSeconds(handleResetDelay);
            if (!riding) ResetHandle();
        }

        void ResetHandle()
        {
            t = 0f;
            if (handle != null && startPoint != null) handle.transform.position = startPoint.position;
        }
    }
}
