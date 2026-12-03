using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Piedra lanzada por el monstruo. Daña al jugador al tocarle; se puede destruir disparándole.
    /// Se crea por código (no necesita prefab).
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider), typeof(Health))]
    public class MonsterProjectile : MonoBehaviour
    {
        public float damage = 10f;
        public float lifetime = 6f;

        static Material sharedMaterial;

        public static MonsterProjectile Spawn(Vector3 position, Vector3 velocity, float damage)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "MonsterProjectile";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.45f;

            var r = go.GetComponent<Renderer>();
            if (sharedMaterial == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                sharedMaterial = new Material(shader) { color = new Color(0.35f, 0.25f, 0.2f) };
            }
            r.sharedMaterial = sharedMaterial;

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rb.linearVelocity = velocity;
            rb.angularVelocity = Random.insideUnitSphere * 8f;

            go.GetComponent<SphereCollider>().isTrigger = true;
            go.AddComponent<Health>().SetMax(1f);

            var p = go.AddComponent<MonsterProjectile>();
            p.damage = damage;
            return p;
        }

        void Start()
        {
            GetComponent<Health>().Died += () => Destroy(gameObject);
            Destroy(gameObject, lifetime);
        }

        void OnTriggerEnter(Collider other)
        {
            if (PlayerRig.IsPlayer(other))
            {
                PlayerRig.Instance.Health.TakeDamage(damage, DamageType.Monster);
                Destroy(gameObject);
                return;
            }

            // Se rompe contra paredes, suelo u objetos sólidos (no contra el propio monstruo)
            if (!other.isTrigger && other.GetComponentInParent<MonsterCombatAI>() == null)
                Destroy(gameObject);
        }
    }
}
