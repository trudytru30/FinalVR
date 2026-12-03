using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SIIN
{
    /// <summary>
    /// Va en la raíz del XR Origin. Corrige dos cosas que el CharacterController no controla porque
    /// la cabeza se mueve por "tracking" (en las gafas al moverte físicamente; en el simulador con WASD/Q/E):
    ///  1) La cabeza NO atraviesa paredes: si el movimiento de la cabeza respecto al cuerpo la mete en una
    ///     pared, se empuja todo el jugador hacia atrás (push-back horizontal).
    ///  2) Altura de la cabeza limitada respecto a los pies: no se puede bajar del suelo ni "volar" subiendo con E.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class HeadGuard : MonoBehaviour
    {
        [Header("Altura de la cabeza (sobre los pies)")]
        public float minHeadHeight = 0.4f;
        public float maxHeadHeight = 2.1f;

        [Header("Paredes")]
        public float headRadius = 0.16f;
        public LayerMask blockingLayers = ~(1 << 2); // todo menos Ignore Raycast (triggers)

        XROrigin origin;
        Transform cam;
        Transform cameraOffset;
        CharacterController cc;
        Vector3 lastHeadLocal;
        bool hasLast;
        readonly Collider[] overlaps = new Collider[16];
        readonly RaycastHit[] hits = new RaycastHit[16];

        void Awake()
        {
            origin = GetComponent<XROrigin>();
            cc = GetComponent<CharacterController>();
        }

        void LateUpdate()
        {
            if (origin == null || origin.Camera == null) return;
            cam = origin.Camera.transform;
            cameraOffset = origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : cam.parent;

            ClampHeight();
            BlockWalls();
        }

        void ClampHeight()
        {
            if (cameraOffset == null) return;
            float baseOffset = origin.CurrentTrackingOriginMode == UnityEngine.XR.TrackingOriginModeFlags.Floor ? 0f : origin.CameraYOffset;
            float camLocalY = cam.localPosition.y;
            float desiredHead = Mathf.Clamp(baseOffset + camLocalY, minHeadHeight, maxHeadHeight);

            var p = cameraOffset.localPosition;
            float newY = desiredHead - camLocalY;
            if (!Mathf.Approximately(p.y, newY))
            {
                p.y = newY;
                cameraOffset.localPosition = p;
            }
        }

        void BlockWalls()
        {
            Vector3 head = cam.position;
            Vector3 headLocal = transform.InverseTransformPoint(head);
            Vector3 correction = Vector3.zero;

            if (hasLast)
            {
                // Dónde estaría la cabeza si sólo se hubiera movido el cuerpo (locomoción, teletransporte...):
                // sólo barremos el movimiento "de tracking", así el teletransporte o la escalada no se bloquean.
                Vector3 from = transform.TransformPoint(lastHeadLocal);
                Vector3 delta = head - from;
                delta.y = 0f;
                float dist = delta.magnitude;
                if (dist > 0.0005f)
                {
                    Vector3 dir = delta / dist;
                    if (NearestHit(from, dir, dist, out float hitDist))
                    {
                        Vector3 allowed = from + dir * Mathf.Max(0f, hitDist - 0.01f);
                        correction = allowed - new Vector3(head.x, from.y, head.z);
                        correction.y = 0f;
                    }
                }
            }

            // Si aún queda dentro de algo (p. ej. empezó dentro), sacarla por el camino más corto
            Vector3 corrected = head + correction;
            int n = Physics.OverlapSphereNonAlloc(corrected, headRadius, overlaps, blockingLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = overlaps[i];
                if (!Blocks(c)) continue;
                if (Physics.ComputePenetration(SphereProbe(), corrected, Quaternion.identity,
                        c, c.transform.position, c.transform.rotation, out Vector3 pdir, out float pdist))
                {
                    Vector3 push = pdir * pdist;
                    push.y = 0f;
                    correction += push;
                    corrected += push;
                }
            }

            if (correction.sqrMagnitude > 1e-8f)
            {
                transform.position += correction;
                Physics.SyncTransforms();
            }

            lastHeadLocal = transform.InverseTransformPoint(cam.position);
            hasLast = true;
        }

        bool NearestHit(Vector3 from, Vector3 dir, float dist, out float hitDist)
        {
            hitDist = float.MaxValue;
            int n = Physics.SphereCastNonAlloc(from, headRadius, dir, hits, dist, blockingLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (!Blocks(hits[i].collider)) continue;
                if (hits[i].distance <= 0f) continue; // empezaba dentro: lo resuelve el depenetrado
                if (hits[i].distance < hitDist) hitDist = hits[i].distance;
            }
            return hitDist < float.MaxValue;
        }

        /// <summary>Sólo bloquean las paredes/suelos estáticos (no el propio jugador, objetos que se cogen, ni el monstruo).</summary>
        bool Blocks(Collider c)
        {
            if (c == null || c.isTrigger) return false;
            if (c == cc || PlayerRig.IsPlayer(c)) return false;
            var rb = c.attachedRigidbody;
            if (rb != null && !rb.isKinematic) return false;
            if (c.GetComponentInParent<XRBaseInteractable>() != null) return false;
            if (c.GetComponentInParent<MonsterChaser>() != null) return false;
            return true;
        }

        SphereCollider probe;
        SphereCollider SphereProbe()
        {
            if (probe == null)
            {
                var go = new GameObject("HeadGuardProbe") { hideFlags = HideFlags.HideAndDontSave };
                go.layer = 2;
                probe = go.AddComponent<SphereCollider>();
                probe.isTrigger = true;
                probe.enabled = false; // ComputePenetration funciona con colliders desactivados
            }
            probe.radius = headRadius;
            return probe;
        }

        void OnDestroy()
        {
            if (probe != null) Destroy(probe.gameObject);
        }
    }
}
