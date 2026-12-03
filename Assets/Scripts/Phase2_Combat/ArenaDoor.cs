using System.Collections;
using UnityEngine;

namespace SIIN
{
    /// <summary>Puerta de la arena: empieza abierta (levantada) y baja para encerrar al jugador con el monstruo.</summary>
    public class ArenaDoor : MonoBehaviour
    {
        public Vector3 closedLocalPosition;
        public Vector3 openLocalPosition;
        public float closeDuration = 1.2f;

        public bool IsClosed { get; private set; }

        void Start()
        {
            transform.localPosition = openLocalPosition;
            IsClosed = false;
        }

        public void Close()
        {
            if (!IsClosed) StartCoroutine(Move(openLocalPosition, closedLocalPosition, true));
        }

        public void Open()
        {
            if (IsClosed) StartCoroutine(Move(closedLocalPosition, openLocalPosition, false));
        }

        IEnumerator Move(Vector3 from, Vector3 to, bool closing)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, closeDuration);
                // Caída con aceleración: se nota más "pesada"
                float k = closing ? t * t : 1f - (1f - t) * (1f - t);
                transform.localPosition = Vector3.Lerp(from, to, k);
                yield return null;
            }
            transform.localPosition = to;
            IsClosed = closing;
        }
    }
}
