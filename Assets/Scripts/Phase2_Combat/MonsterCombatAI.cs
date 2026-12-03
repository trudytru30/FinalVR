using System.Collections;
using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Fase 2: IA de combate sencilla del monstruo.
    ///  - Persigue al jugador dentro de la arena.
    ///  - Cuerpo a cuerpo con aviso previo (parpadeo) si está cerca.
    ///  - Lanza piedras si está lejos.
    ///  - Se aturde con golpes fuertes. Se enfurece por debajo del 50% de vida.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class MonsterCombatAI : MonoBehaviour
    {
        enum State { Idle, Chase, MeleeWindup, RangedWindup, Stunned, Dead }

        [Header("Arena")]
        public Transform arenaCenter;
        public float arenaRadius = 12f;

        [Header("Movimiento")]
        public float moveSpeed = 2f;
        public float turnSpeed = 5f;

        [Header("Cuerpo a cuerpo")]
        public float meleeRange = 2.2f;
        public float meleeDamage = 15f;
        public float meleeWindup = 0.7f;
        public float meleeCooldown = 1.5f;

        [Header("A distancia")]
        public float rangedMinDistance = 5f;
        public float rangedCooldown = 6f;
        public float rangedWindup = 0.9f;
        public float projectileSpeed = 11f;
        public float projectileDamage = 10f;
        public Transform throwPoint;

        [Header("Aturdimiento / furia")]
        public float stunThreshold = 25f;
        public float stunDuration = 1.5f;
        public float rageSpeedMultiplier = 1.5f;

        [Header("Visual")]
        public Renderer[] bodyRenderers;
        public Color baseColor = new Color(0.55f, 0.08f, 0.08f);
        public Color windupColor = new Color(1f, 0.85f, 0.1f);
        public Color hurtColor = Color.white;
        public Color stunColor = new Color(0.3f, 0.4f, 1f);

        Health health;
        State state = State.Idle;
        float nextMelee, nextRanged;
        bool enraged;
        MaterialPropertyBlock mpb;
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");
        float flashUntil;
        Color flashColor;

        void Awake()
        {
            health = GetComponent<Health>();
            mpb = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        public void BeginCombat()
        {
            enabled = true;
            health.invulnerable = false;
            state = State.Chase;
            nextMelee = Time.time + 1f;
            nextRanged = Time.time + 3f;
        }

        public void StopCombat()
        {
            StopAllCoroutines();
            if (state != State.Dead) state = State.Idle;
        }

        float Speed => moveSpeed * (enraged ? rageSpeedMultiplier : 1f);
        float CooldownScale => enraged ? 0.65f : 1f;

        void Update()
        {
            UpdateColor();

            var player = PlayerRig.Instance;
            if (player == null || state != State.Chase) return;

            Vector3 toPlayer = player.FeetPosition - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (toPlayer.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer), turnSpeed * Time.deltaTime);

            if (dist <= meleeRange && Time.time >= nextMelee)
            {
                StartCoroutine(MeleeAttack());
                return;
            }

            if (dist >= rangedMinDistance && Time.time >= nextRanged)
            {
                StartCoroutine(RangedAttack());
                return;
            }

            if (dist > meleeRange * 0.8f)
            {
                Vector3 next = transform.position + toPlayer.normalized * Speed * Time.deltaTime;
                transform.position = ClampToArena(next);
            }
        }

        Vector3 ClampToArena(Vector3 p)
        {
            if (arenaCenter == null) return p;
            Vector3 c = arenaCenter.position;
            Vector3 off = p - c;
            off.y = 0f;
            if (off.magnitude > arenaRadius) off = off.normalized * arenaRadius;
            return new Vector3(c.x + off.x, p.y, c.z + off.z);
        }

        IEnumerator MeleeAttack()
        {
            state = State.MeleeWindup;
            Flash(windupColor, meleeWindup);
            yield return new WaitForSeconds(meleeWindup);
            if (state != State.MeleeWindup) yield break; // interrumpido (aturdido)

            var player = PlayerRig.Instance;
            if (player != null)
            {
                Vector3 d = player.FeetPosition - transform.position;
                d.y = 0f;
                if (d.magnitude <= meleeRange + 0.6f)
                    player.Health.TakeDamage(meleeDamage, DamageType.Monster);
            }

            nextMelee = Time.time + meleeCooldown * CooldownScale;
            state = State.Chase;
        }

        IEnumerator RangedAttack()
        {
            state = State.RangedWindup;
            Flash(windupColor, rangedWindup);
            yield return new WaitForSeconds(rangedWindup);
            if (state != State.RangedWindup) yield break;

            var player = PlayerRig.Instance;
            if (player != null)
            {
                Vector3 origin = throwPoint != null ? throwPoint.position : transform.position + Vector3.up * 2.5f;
                Vector3 dir = (player.Head.position - Vector3.up * 0.3f - origin).normalized;
                MonsterProjectile.Spawn(origin, dir * projectileSpeed, projectileDamage);
            }

            nextRanged = Time.time + rangedCooldown * CooldownScale;
            state = State.Chase;
        }

        void OnDamaged(float amount, DamageType type)
        {
            ScoreManager.Instance?.RegisterHit(type);
            Flash(hurtColor, 0.12f);

            if (!enraged && health.Normalized < 0.5f)
            {
                enraged = true;
                GameManager.Instance?.ShowMessage("¡El monstruo se enfurece!", 2f);
            }

            if (amount >= stunThreshold && state != State.Dead && state != State.Idle)
                StartCoroutine(Stun());
        }

        IEnumerator Stun()
        {
            StopCoroutineSafe();
            state = State.Stunned;
            Flash(stunColor, stunDuration);
            yield return new WaitForSeconds(stunDuration);
            if (state == State.Stunned) state = State.Chase;
        }

        void StopCoroutineSafe()
        {
            // Cancela ataques en curso, pero no la corrutina de aturdimiento que se va a lanzar
            if (state == State.MeleeWindup || state == State.RangedWindup) state = State.Stunned;
        }

        void OnDied()
        {
            state = State.Dead;
            StopAllCoroutines();
            StartCoroutine(DeathAnimation());
        }

        IEnumerator DeathAnimation()
        {
            Quaternion from = transform.rotation;
            Quaternion to = from * Quaternion.Euler(-90f, 0f, 0f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(from, to, t * t);
                yield return null;
            }
        }

        void Flash(Color c, float duration)
        {
            flashColor = c;
            flashUntil = Time.time + duration;
        }

        void UpdateColor()
        {
            if (bodyRenderers == null) return;
            Color c = Time.time < flashUntil
                ? (Mathf.Repeat(Time.time * 10f, 1f) > 0.5f ? flashColor : baseColor)
                : (enraged ? Color.Lerp(baseColor, Color.red, 0.5f) : baseColor);

            mpb.SetColor(BaseColorId, c);
            mpb.SetColor(ColorId, c);
            foreach (var r in bodyRenderers) if (r != null) r.SetPropertyBlock(mpb);
        }
    }
}
