using UnityEngine;

namespace SIIN
{
    /// <summary>Al cruzarlo el jugador termina la fase 1 y comienza la transición a la arena.</summary>
    [RequireComponent(typeof(Collider))]
    public class ArenaEntryTrigger : MonoBehaviour
    {
        void Awake() => GetComponent<Collider>().isTrigger = true;

        // Stay en vez de Enter: si el jugador ya estaba dentro cuando empieza el parkour, también cuenta.
        void OnTriggerStay(Collider other)
        {
            if (PlayerRig.IsPlayer(other)) GameManager.Instance?.OnPlayerEnteredArena();
        }
    }
}
