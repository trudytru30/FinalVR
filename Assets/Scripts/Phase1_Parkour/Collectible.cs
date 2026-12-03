using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Coleccionable (antigüedad). Se recoge tocándolo con el cuerpo o con la mano.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Collectible : MonoBehaviour
    {
        public int points = 100;
        public float spinSpeed = 90f;
        public float bobAmplitude = 0.1f;
        public float bobSpeed = 2f;

        Vector3 basePos;
        bool collected;

        void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            // Trigger contra trigger (manos) necesita un rigidbody
            var rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        void Start() => basePos = transform.position;

        void Update()
        {
            transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobAmplitude);
        }

        void OnTriggerEnter(Collider other)
        {
            if (collected || !PlayerRig.IsPlayer(other)) return;
            collected = true;
            ScoreManager.Instance?.AddCollectible(points);
            gameObject.SetActive(false);
        }
    }
}
