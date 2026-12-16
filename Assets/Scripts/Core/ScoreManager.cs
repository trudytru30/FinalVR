using System;
using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Puntuación: coleccionables (fase 1) + evaluación del combate por tiempo y eficacia (fase 2).
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        [Header("Combate")]
        public int victoryPoints = 1000;
        [Tooltip("Por debajo de este tiempo (s) se suman puntos extra.")]
        public float combatParTime = 120f;
        public int pointsPerSecondUnderPar = 10;
        public int maxAccuracyBonus = 500;
        public int penaltyPerDamageTaken = 5;

        [Header("Parkour")]
        public int penaltyPerFall = 50;

        // Fase 1
        public int CollectiblePoints { get; private set; }
        public int CollectedCount { get; private set; }
        public int TotalCollectibles { get; private set; }
        public int Falls { get; private set; }
        public float ParkourTime { get; private set; }

        // Fase 2
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }
        public int MeleeHits { get; private set; }
        public int ThrowHits { get; private set; }
        public float DamageTaken { get; private set; }
        public float CombatTime { get; private set; }
        public int CombatScore { get; private set; }

        public int TotalScore => Mathf.Max(0, CollectiblePoints - Falls * penaltyPerFall) + CombatScore;
        public float Accuracy => ShotsFired > 0 ? (float)ShotsHit / ShotsFired : 0f;

        public event Action ScoreChanged;

        float parkourStart, combatStart;
        bool inCombat, inParkour;

        /// <summary>Tiempo de la fase 1 en curso (se congela al llegar a la arena).</summary>
        public float ParkourElapsed => inParkour ? Time.time - parkourStart : ParkourTime;

        void Awake() => Instance = this;

        void Start()
        {
            TotalCollectibles = FindObjectsByType<Collectible>(FindObjectsSortMode.None).Length;

            if (PlayerRig.Instance != null && PlayerRig.Instance.Health != null)
                PlayerRig.Instance.Health.Damaged += (amount, _) => { if (inCombat) DamageTaken += amount; Notify(); };

            Notify();
        }

        void Update()
        {
            if (inCombat) CombatTime = Time.time - combatStart;
        }

        // ---------- Fase 1 ----------
        public void BeginParkour() { parkourStart = Time.time; inParkour = true; }
        public void EndParkour()
        {
            if (!inParkour) return;
            inParkour = false;
            ParkourTime = Time.time - parkourStart;
            Notify();
        }

        public void AddCollectible(int points)
        {
            CollectiblePoints += points;
            CollectedCount++;
            Notify();
        }

        public void RegisterFall() { Falls++; Notify(); }

        // ---------- Fase 2 ----------
        public void BeginCombat()
        {
            inCombat = true;
            combatStart = Time.time;
            Notify();
        }

        public void RegisterShot(bool hit)
        {
            if (!inCombat) return;
            ShotsFired++;
            if (hit) ShotsHit++;
            Notify();
        }

        public void RegisterHit(DamageType type)
        {
            if (!inCombat) return;
            if (type == DamageType.Melee) MeleeHits++;
            else if (type == DamageType.Thrown) ThrowHits++;
            Notify();
        }

        public void EndCombat(bool won)
        {
            inCombat = false;
            CombatTime = Time.time - combatStart;

            if (won)
            {
                float timeBonus = Mathf.Max(0f, combatParTime - CombatTime) * pointsPerSecondUnderPar;
                float accuracyBonus = Accuracy * maxAccuracyBonus;
                float damagePenalty = DamageTaken * penaltyPerDamageTaken;
                CombatScore = Mathf.Max(0, Mathf.RoundToInt(victoryPoints + timeBonus + accuracyBonus - damagePenalty));
            }
            Notify();
        }

        public string BuildSummary()
        {
            return $"Coleccionables: {CollectedCount}/{TotalCollectibles}  (+{CollectiblePoints})\n" +
                   $"Caídas: {Falls}  (-{Falls * penaltyPerFall})\n" +
                   $"Parkour: {ParkourTime:0.0}s\n" +
                   $"Combate: {CombatTime:0.0}s | Precisión {Accuracy * 100f:0}% | Daño recibido {DamageTaken:0}\n" +
                   $"Golpes: {MeleeHits} cuerpo a cuerpo, {ThrowHits} lanzados\n" +
                   $"PUNTUACIÓN TOTAL: {TotalScore}";
        }

        void Notify() => ScoreChanged?.Invoke();
    }
}
