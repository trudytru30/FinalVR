using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace SIIN
{
    /// <summary>
    /// Va en el XR Interaction Simulator. Si hay unas gafas reales conectadas (Quest 2 por Meta Horizon Link),
    /// desactiva el simulador para que no se pelee con los mandos reales. Sin gafas, el simulador sigue activo.
    /// </summary>
    public class SimulatorAutoDisable : MonoBehaviour
    {
        [Tooltip("Segundos que se espera a que aparezcan las gafas reales antes de decidir.")]
        public float detectionWindow = 3f;

        IEnumerator Start()
        {
            float end = Time.realtimeSinceStartup + detectionWindow;
            while (Time.realtimeSinceStartup < end)
            {
                if (RealHmdConnected())
                {
                    Debug.Log("[SIIN] Gafas reales detectadas: se desactiva el XR Interaction Simulator.");
                    gameObject.SetActive(false);
                    yield break;
                }
                yield return null;
            }
            Debug.Log("[SIIN] No hay gafas conectadas: se usa el XR Interaction Simulator (teclado y ratón).");
        }

        static bool RealHmdConnected()
        {
            foreach (var device in InputSystem.devices)
                if (device is XRHMD && !(device is XRSimulatedHMD) && device.added)
                    return true;
            return false;
        }
    }
}
