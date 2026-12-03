using UnityEngine;

namespace SIIN
{
    /// <summary>Acerca el arma a la caja para recargarla.</summary>
    [RequireComponent(typeof(Collider))]
    public class AmmoCrate : MonoBehaviour
    {
        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            var blaster = other.GetComponentInParent<VRBlaster>();
            if (blaster == null || blaster.Ammo == blaster.maxAmmo) return;
            blaster.Refill();
            GameManager.Instance?.ShowMessage("Munición recargada", 1f);
        }
    }
}
