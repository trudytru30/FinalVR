using System.Linq;
using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Caja de munición: siempre tiene un cargador lleno encima. Cuando lo coges, al poco aparece otro.
    /// </summary>
    public class AmmoCrate : MonoBehaviour
    {
        public Magazine magazinePrefab;
        public Transform spawnPoint;
        public float respawnDelay = 1f;
        [Tooltip("Máximo de cargadores sueltos en la escena (para no llenarla).")]
        public int maxLooseMagazines = 6;

        Magazine current;
        float spawnAt;

        void Start() => Spawn();

        void Update()
        {
            if (magazinePrefab == null || spawnPoint == null) return;

            if (current != null)
            {
                bool taken = current.IsSeated || current.IsHeld ||
                             (current.transform.position - spawnPoint.position).sqrMagnitude > 0.16f;
                if (!taken) return;
                current = null;
                spawnAt = Time.time + respawnDelay;
            }

            if (Time.time >= spawnAt && Magazine.All.Count(m => !m.IsSeated) < maxLooseMagazines)
                Spawn();
        }

        void Spawn()
        {
            if (magazinePrefab == null || spawnPoint == null) return;
            current = Instantiate(magazinePrefab, spawnPoint.position, spawnPoint.rotation);
            current.SetResting();
        }
    }
}
