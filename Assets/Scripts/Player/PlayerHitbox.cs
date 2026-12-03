using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Cápsula trigger que sigue a la cabeza. Sirve para que el jugador active triggers
    /// (coleccionables, checkpoints, zonas de muerte...) aunque se mueva por teletransporte,
    /// y para recibir los proyectiles del monstruo.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class PlayerHitbox : MonoBehaviour
    {
        public float radius = 0.25f;

        PlayerRig rig;
        Rigidbody rb;
        CapsuleCollider capsule;

        void Awake()
        {
            rig = GetComponentInParent<PlayerRig>();
            rb = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();

            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.None;
            capsule.isTrigger = true;
            capsule.direction = 1;
            capsule.radius = radius;
        }

        void FixedUpdate()
        {
            if (rig == null) return;
            Vector3 head = rig.Head.position;
            float feetY = rig.transform.position.y;
            float height = Mathf.Max(0.5f, head.y - feetY + 0.1f);

            capsule.height = height;
            rb.MovePosition(new Vector3(head.x, feetY + height * 0.5f, head.z));
            rb.MoveRotation(Quaternion.identity);
        }
    }
}
