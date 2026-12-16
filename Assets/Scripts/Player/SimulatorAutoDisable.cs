using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using InputDevice = UnityEngine.XR.InputDevice;
using XRCommonUsages = UnityEngine.XR.CommonUsages;

namespace SIIN
{
    /// <summary>
    /// Va en el XR Interaction Simulator. Si hay unas gafas reales (Quest 2 por Meta Horizon Link), quita el
    /// simulador para que su cabeza y mandos falsos no se peleen con los reales (si no, la cámara se queda a ras
    /// del suelo). Lo comprueba durante TODA la partida, no solo al principio: con Link las gafas pueden tardar
    /// varios segundos en aparecer, o ponérselas después de darle a Play.
    /// </summary>
    public class SimulatorAutoDisable : MonoBehaviour
    {
        [Tooltip("Cada cuántos segundos se comprueba si hay gafas reales.")]
        public float checkInterval = 0.5f;

        static readonly List<InputDevice> heads = new List<InputDevice>();

        void Awake()
        {
            // El simulador, por defecto, BORRA las gafas reales del Input System al arrancar. Si luego lo quitamos,
            // la cámara se queda sin tracking (a ras del suelo). En el prefab ya está desactivado; esto lo asegura.
            var lifecycle = GetComponent<SimulatedDeviceLifecycleManager>();
            if (lifecycle != null) lifecycle.removeOtherHMDDevices = false;
        }

        IEnumerator Start()
        {
            Debug.Log("[SIIN] Simulador activo hasta que se detecten gafas reales (teclado y ratón).");
            var wait = new WaitForSecondsRealtime(checkInterval);
            while (true)
            {
                if (RealHmdConnected())
                {
                    Debug.Log("[SIIN] Gafas reales detectadas: se quita el XR Interaction Simulator.");
                    Destroy(gameObject); // al destruirse retira su cabeza y mandos simulados
                    yield break;
                }
                yield return wait;
            }
        }

        static bool RealHmdConnected()
        {
            // 1) Sistema XR clásico: aquí solo aparecen dispositivos reales (el simulador vive en el Input System)
            heads.Clear();
            InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, heads);
            foreach (var d in heads)
            {
                if (!d.isValid) continue;
                // Si las gafas informan de presencia, solo cuenta cuando están puestas
                if (d.TryGetFeatureValue(XRCommonUsages.userPresence, out bool present) && !present) continue;
                return true;
            }

            // 2) Input System: un XRHMD que no sea el simulado
            foreach (var device in InputSystem.devices)
                if (device is XRHMD && !(device is XRSimulatedHMD) && device.added)
                    return true;
            return false;
        }
    }
}
