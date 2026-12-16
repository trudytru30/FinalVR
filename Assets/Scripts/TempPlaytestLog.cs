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
                string.Join("\n", hands) + "\n" + Muzzle());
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
