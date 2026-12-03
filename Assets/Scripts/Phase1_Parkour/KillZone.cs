using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Zona de caída. El jugador reaparece en el último checkpoint (penalización de puntos y de tiempo,
    /// porque el monstruo sigue avanzando). Los objetos lanzables que caen vuelven a su sitio.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class KillZone : MonoBehaviour
    {
        public float fallDamage = 10f;
        float lastTrigger = -10f;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var throwable = other.GetComponentInParent<Throwable>();
            if (throwable != null) { throwable.ResetToStart(); return; }

            if (!PlayerRig.IsPlayer(other) || Time.time - lastTrigger < 1f) return;
            lastTrigger = Time.time;

            var rig = PlayerRig.Instance;
            var cp = Checkpoint.Last;
            if (cp == null)
            {
                GameManager.Instance?.OnPlayerDied("Has caído al vacío");
                return;
            }

            rig.TeleportTo(cp.SpawnPosition, cp.SpawnForward);
            ScoreManager.Instance?.RegisterFall();
            rig.Health.TakeDamage(fallDamage, DamageType.Environment);

            var gm = GameManager.Instance;
            if (gm != null && gm.monsterChaser != null && cp.monsterWaypointIndex >= 0)
                gm.monsterChaser.RewindTo(cp.monsterWaypointIndex);
        }
    }
}
