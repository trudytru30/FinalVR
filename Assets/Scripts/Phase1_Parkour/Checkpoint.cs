using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Punto de reaparición. El último checkpoint tocado es donde vuelves si caes.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        public static Checkpoint Last { get; private set; }

        [Tooltip("Waypoint del monstruo al que se le devuelve si el jugador reaparece aquí (-1 = no mover).")]
        public int monsterWaypointIndex = -1;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnDestroy() { if (Last == this) Last = null; }

        void OnTriggerEnter(Collider other)
        {
            if (PlayerRig.IsPlayer(other)) Last = this;
        }

        public Vector3 SpawnPosition => transform.position;
        public Vector3 SpawnForward => transform.forward;
    }
}
