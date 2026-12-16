using System;
using UnityEngine;
using UnityEngine.Events;

namespace SIIN
{
    public enum DamageType { Bullet, Melee, Thrown, Monster, Environment }

    /// <summary>
    /// Vida genérica. La usan el jugador, el monstruo y los proyectiles destruibles.
    /// </summary>
    public class Health : MonoBehaviour
    {
        [SerializeField] float maxHealth = 100f;
        [Tooltip("Si está activo no recibe daño (p. ej. el monstruo durante la fase 1).")]
        public bool invulnerable;

        [Tooltip("Frames de invulnerabilidad: segundos sin recibir daño después de cada golpe (0 = sin).")]
        public float invulnerabilityAfterHit = 0f;

        public UnityEvent onDeath;

        float invulnerableUntil;
        /// <summary>Está en sus frames de invulnerabilidad tras un golpe.</summary>
        public bool InHitInvulnerability => Time.time < invulnerableUntil;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;
        public bool IsDead => Current <= 0f;

        /// <summary>(cantidad, tipo) — se lanza después de aplicar el daño.</summary>
        public event Action<float, DamageType> Damaged;
        public event Action Died;

        void Awake() => Current = maxHealth;

        public void SetMax(float value, bool refill = true)
        {
            maxHealth = value;
            if (refill) Current = value;
        }

        public void TakeDamage(float amount, DamageType type)
        {
            if (invulnerable || IsDead || amount <= 0f) return;
            if (InHitInvulnerability) return;
            if (invulnerabilityAfterHit > 0f) invulnerableUntil = Time.time + invulnerabilityAfterHit;

            Current = Mathf.Max(0f, Current - amount);
            Damaged?.Invoke(amount, type);

            if (IsDead)
            {
                Died?.Invoke();
                onDeath?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
        }
    }
}
