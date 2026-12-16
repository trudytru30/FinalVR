// TEMPORAL (prueba de partida): escribe la posición del jugador en Temp/siin_pos.txt. Se borra al terminar.
using System.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace SIIN
{
    public class TempPlaytestLog : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create() => DontDestroyOnLoad(new GameObject("TempPlaytestLog").AddComponent<TempPlaytestLog>().gameObject);

        float next;
        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 0.03f;
            var rig = PlayerRig.Instance;
            if (rig == null) return;
            var cc = rig.GetComponent<CharacterController>();
            var gm = GameManager.Instance;
            var monster = FindAnyObjectByType<MonsterChaser>();
            var mh = monster ? monster.GetComponent<Health>() : null;
            var hands = FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None).OrderBy(h => h.handedness)
                .Select(h => $"{h.handedness}:{h.transform.position.ToString("F2")}:{(h.hasSelection ? h.interactablesSelected[0].transform.name : "-")}");
            System.IO.File.WriteAllText("Temp/siin_pos.txt",
                $"t={Time.time:F1} fase={(gm ? gm.Phase.ToString() : "-")} pies={rig.FeetPosition:F2} suelo={(cc ? cc.isGrounded : false)} " +
                $"cabeza={rig.Head.position:F2} vida={rig.Health.Current:0} monstruo={(monster ? monster.transform.position.ToString("F1") : "-")} " +
                $"yaw={rig.Head.eulerAngles.y:F0} vidaMonstruo={(mh ? mh.Current : -1):0} balas={(FindAnyObjectByType<VRBlaster>() is VRBlaster bl ? bl.Ammo : -1)}\n" +
                string.Join("\n", hands) + "\n" + Muzzle() + "\n" + HandsInfo());
        }

        static string HandsInfo()
        {
            var cam = Camera.main;
            return string.Join("\n", FindObjectsByType<HandVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(hv =>
            {
                var r = hv.model ? hv.model.GetComponentInChildren<Renderer>(true) : null;
                string rs = r == null ? "sin renderer" :
                    $"rend={r.enabled}/{r.gameObject.activeInHierarchy} visible={r.isVisible} bounds={r.bounds.center:F2}/{r.bounds.size:F2} " +
                    $"escala={r.transform.lossyScale:F2} capa={r.gameObject.layer} enCamara={(cam ? (cam.cullingMask & (1 << r.gameObject.layer)) != 0 : false)}";
                return $"HandVisual {(hv.isLeft ? "L" : "R")} activo={hv.isActiveAndEnabled} pos={hv.transform.position:F2} model={(hv.model ? hv.model.position.ToString("F2") : "null")} {rs}";
            })) + $"\ncam={(cam ? cam.name + " near=" + cam.nearClipPlane + " pos=" + cam.transform.position.ToString("F2") : "null")}";
        }

        static string Muzzle()
        {
            var b = FindAnyObjectByType<VRBlaster>();
            if (b == null) return "";
            var m = b.muzzle != null ? b.muzzle : b.transform;
            string hit = Physics.Raycast(m.position, m.forward, out var h, 60f, b.hitMask, QueryTriggerInteraction.Collide) ? $"{h.collider.name}@{h.distance:F1}" : "nada";
            var mon = FindAnyObjectByType<MonsterCombatAI>();
            return $"canon={m.position:F2} dir={m.forward:F2} apunta={hit} combate={(mon ? mon.transform.position.ToString("F1") : "-")}";
        }
    }
}
