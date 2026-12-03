using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Fase 1: el monstruo sigue un recorrido de waypoints a velocidad mínima constante (ritmo de avance).
    /// Si se queda muy atrás acelera (efecto "goma") para mantener la presión.
    /// Si alcanza al jugador → Game Over.
    /// </summary>
    public class MonsterChaser : MonoBehaviour
    {
        public Transform[] waypoints;

        [Header("Velocidad")]
        [Tooltip("Ritmo mínimo de avance (m/s).")]
        public float speed = 2.4f;
        [Tooltip("Velocidad cuando está demasiado lejos del jugador.")]
        public float catchUpSpeed = 5.5f;
        public float maxLeashDistance = 20f;
        public float startDelay = 2f;
        public float turnSpeed = 6f;

        [Header("Captura")]
        public bool killOnCatch = true;
        public float catchDistance = 1.3f;

        [HideInInspector] public bool rushToEnd;

        int index;
        bool chasing;
        float startTime;

        public bool ReachedEnd => waypoints == null || index >= waypoints.Length;
        public int CurrentWaypoint => index;

        public void StartChase()
        {
            chasing = true;
            startTime = Time.time + startDelay;
        }

        public void StopChase() => chasing = false;

        /// <summary>Usado al reaparecer en un checkpoint: devuelve al monstruo a un waypoint anterior.</summary>
        public void RewindTo(int waypointIndex)
        {
            if (waypoints == null || waypoints.Length == 0) return;
            waypointIndex = Mathf.Clamp(waypointIndex, 0, waypoints.Length - 1);
            if (waypointIndex >= index) return; // sólo retrocede, nunca adelanta
            transform.position = waypoints[waypointIndex].position;
            index = waypointIndex + 1;
            startTime = Time.time + startDelay;
        }

        void Update()
        {
            if (!chasing || Time.time < startTime || ReachedEnd) return;

            var player = PlayerRig.Instance;
            float distToPlayer = player != null ? Vector3.Distance(transform.position, player.FeetPosition) : 0f;

            float s = (rushToEnd || distToPlayer > maxLeashDistance) ? catchUpSpeed : speed;

            Vector3 target = waypoints[index].position;
            Vector3 dir = target - transform.position;
            transform.position = Vector3.MoveTowards(transform.position, target, s * Time.deltaTime);

            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), turnSpeed * Time.deltaTime);

            if ((transform.position - target).sqrMagnitude < 0.01f) index++;

            if (killOnCatch && player != null)
            {
                Vector3 d = player.FeetPosition - transform.position;
                float horizontal = new Vector2(d.x, d.z).magnitude;
                if (horizontal < catchDistance && Mathf.Abs(d.y) < 2.5f)
                    GameManager.Instance?.OnPlayerCaught();
            }
        }

        void OnDrawGizmos()
        {
            if (waypoints == null) return;
            Gizmos.color = Color.red;
            for (int i = 0; i < waypoints.Length - 1; i++)
                if (waypoints[i] != null && waypoints[i + 1] != null)
                    Gizmos.DrawLine(waypoints[i].position, waypoints[i + 1].position);
        }
    }
}
