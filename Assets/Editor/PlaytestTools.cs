using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;

namespace SIIN.EditorTools
{
    /// <summary>
    /// Atajos para probar el juego en Play sin tener que recorrerlo entero (menú SIIN > Pruebas).
    /// "Volcar estado" escribe un informe en la consola y en Temp/siin_playtest.txt.
    /// </summary>
    public static class PlaytestTools
    {
        const string M = "SIIN/Pruebas/";

        [MenuItem(M + "Volcar estado", priority = 100)]
        static void Dump()
        {
            var sb = new StringBuilder("[SIIN-PRUEBA]\n");
            var gm = GameManager.Instance;
            var rig = PlayerRig.Instance;
            sb.AppendLine($"fase={(gm ? gm.Phase.ToString() : "-")}");
            if (rig)
            {
                float headH = rig.Head.position.y - rig.transform.position.y;
                sb.AppendLine($"pies={rig.FeetPosition:F2}  cabeza={rig.Head.position:F2}  alturaCabeza={headH:F2}  vida={rig.Health.Current:0}");
                var move = rig.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider>(true);
                if (move) sb.AppendLine($"velocidadMovimiento={move.moveSpeed:F2} m/s");
                var near = Physics.OverlapCapsule(rig.FeetPosition + Vector3.up * 0.3f + Vector3.forward * 0.3f, rig.Head.position + Vector3.forward * 0.3f, 0.45f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => !c.transform.IsChildOf(rig.transform)).Select(c => $"{c.name}@{c.bounds.center:F1}");
                sb.AppendLine("colisionesDelante=" + string.Join(", ", near));
            }
            var app = Object.FindAnyObjectByType<MonsterAppearance>();
            if (app) sb.AppendLine($"monstruo pos={app.transform.position:F2} sombra={app.shadowForm.activeSelf} completo={app.fullForm.activeSelf} revelado={app.Revealed}");
            var zip = Object.FindAnyObjectByType<Zipline>();
            if (zip) sb.AppendLine($"tirolina montando={zip.IsRiding} manos={zip.HandsOnHandle} progreso={zip.Progress:P0} modoSeleccion={zip.handle.selectMode}");
            var cp = Object.FindAnyObjectByType<ClimbProvider>();
            if (cp) sb.AppendLine($"escalada estado={cp.locomotionState} presa={(cp.climbAnchorInteractable ? cp.climbAnchorInteractable.name : "ninguna")}");
            var screens = Object.FindAnyObjectByType<GameScreens>();
            if (screens) sb.AppendLine($"pantallaInicio={screens.startPanel.activeSelf} pantallaFin={screens.endPanel.activeSelf} titulo='{screens.endTitle.text}'");
            var door = Object.FindAnyObjectByType<ArenaDoor>();
            if (door) sb.AppendLine($"puertaCerrada={door.IsClosed}");
            var sm = ScoreManager.Instance;
            if (sm) sb.AppendLine($"puntos={sm.TotalScore} reliquias={sm.CollectedCount}/{sm.TotalCollectibles}");
            foreach (var i in Hands())
            {
                sb.AppendLine($"mano {i.handedness}: pos={i.transform.position:F2} seleccionando={(i.hasSelection ? i.interactablesSelected[0].transform.name : "nada")} trigger={i.selectActionTrigger}");
                var caster = i.nearInteractionCaster as Component;
                Vector3 o = caster is UnityEngine.XR.Interaction.Toolkit.Interactors.Casters.InteractionCasterBase cb && cb.effectiveCastOrigin ? cb.effectiveCastOrigin.position : i.transform.position;
                var touching = Physics.OverlapSphere(o, 0.1f, 1, QueryTriggerInteraction.Ignore).Select(c => c.name);
                var valid = new System.Collections.Generic.List<UnityEngine.XR.Interaction.Toolkit.Interactables.IXRInteractable>();
                i.GetValidTargets(valid);
                sb.AppendLine($"   origenCercano={o:F2} toca=[{string.Join(",", touching)}] objetivosValidos=[{string.Join(",", valid.Select(v => v.transform.name))}] cercaActivo={i.enableNearCasting} grip={i.selectInput.ReadValue():F2}");
            }

            foreach (var hv in Object.FindObjectsByType<HandVisual>(FindObjectsSortMode.None).OrderBy(h => !h.isLeft))
            {
                string side = hv.isLeft ? "Left" : "Right";
                var wrist = hv.model ? hv.model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "J_" + side + "_Hand") : null;
                var tips = new StringBuilder();
                foreach (var f in new[] { "Thumb", "Index", "Middle", "Ring", "Pinky" })
                {
                    var tip = hv.model ? hv.model.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == $"J_{side}_Hand{f}4") : null;
                    if (tip && wrist) tips.Append($" {f}={(tip.position - wrist.position).magnitude * 100f:0.0}cm");
                }
                bool visible = hv.model && hv.model.GetComponentInChildren<SkinnedMeshRenderer>().isVisible;
                sb.AppendLine($"guante {side}: activo={hv.enabled} grip={hv.Grip:F2} gatillo={hv.Trigger:F2} visible={visible} punta-muñeca:{tips}");
            }

            System.IO.File.WriteAllText("Temp/siin_playtest.txt", sb.ToString());
            Debug.Log(sb.ToString());
        }

        static double dumpAt;

        [MenuItem(M + "Volcar estado dentro de 2 s", priority = 101)]
        static void DumpLater()
        {
            dumpAt = EditorApplication.timeSinceStartup + 2.0;
            EditorApplication.update -= DelayedDump;
            EditorApplication.update += DelayedDump;
        }

        static void DelayedDump()
        {
            if (EditorApplication.timeSinceStartup < dumpAt) return;
            EditorApplication.update -= DelayedDump;
            if (Application.isPlaying) Dump();
        }

        static NearFarInteractor[] Hands() =>
            Object.FindObjectsByType<NearFarInteractor>(FindObjectsSortMode.None).OrderBy(h => h.handedness).ToArray();

        static void Go(Vector3 feet, Vector3 forward)
        {
            if (!Application.isPlaying || PlayerRig.Instance == null) return;
            PlayerRig.Instance.TeleportTo(feet, forward);
            Dump();
        }

        [MenuItem(M + "Ir a: muro de escalada", priority = 0)] static void GoClimb() => Go(new Vector3(0f, 0f, 38.9f), Vector3.forward);
        [MenuItem(M + "Ir a: tirolina", priority = 1)] static void GoZip() => Go(new Vector3(0f, 4.5f, 60.6f), Vector3.forward);
        [MenuItem(M + "Ir a: entrada de la arena", priority = 2)] static void GoArena() => Go(new Vector3(0f, 0f, 109f), Vector3.forward);
        [MenuItem(M + "Ir a: pasillo (pared derecha)", priority = 3)] static void GoWall() => Go(new Vector3(2.2f, 0f, 12f), Vector3.right);

        [MenuItem(M + "Mirar al monstruo", priority = 4)]
        static void LookAtMonster()
        {
            var app = Object.FindAnyObjectByType<MonsterAppearance>();
            var rig = PlayerRig.Instance;
            if (app == null || rig == null) return;
            Vector3 d = app.transform.position - rig.Head.position;
            d.y = 0f;
            rig.Origin.MatchOriginUpCameraForward(Vector3.up, d.normalized);
            Dump();
        }

        [MenuItem(M + "Mirar al monstruo", true)]
        static bool LookValid() => Application.isPlaying;

        [MenuItem(M + "Pulsar JUGAR", priority = 20)]
        static void Play() { GameManager.Instance?.StartGame(); Dump(); }

        [MenuItem(M + "Agarre en modo Toggle (simulador)", priority = 21)]
        static void ToggleGrip()
        {
            // Con el simulador no se pueden mantener dos teclas a la vez desde las pruebas automáticas:
            // en Toggle, G agarra y vuelve a pulsar G suelta.
            foreach (var h in Hands()) h.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.Toggle;
            Dump();
        }

        [MenuItem(M + "Colocar manos en la presa o asa más cercana", priority = 22)]
        static void HandsOnTarget()
        {
            var rig = PlayerRig.Instance;
            var hands = Hands();
            if (rig == null || hands.Length == 0) return;
            Vector3 mid = hands.Aggregate(Vector3.zero, (a, h) => a + h.transform.position) / hands.Length;

            Vector3 target;
            var zip = Object.FindAnyObjectByType<Zipline>();
            var holds = GameObject.Find("ClimbHolds");
            Transform nearestHold = null;
            if (holds)
                nearestHold = holds.GetComponentsInChildren<Transform>().Where(t => t != holds.transform)
                    .OrderBy(t => (t.position - mid).sqrMagnitude).FirstOrDefault();

            if (zip && (zip.handle.transform.position - mid).sqrMagnitude < (nearestHold ? (nearestHold.position - mid).sqrMagnitude : float.MaxValue))
                target = zip.handle.transform.position;
            else if (nearestHold)
                target = nearestHold.position + Vector3.back * 0.1f - (hands.Last().transform.position - mid); // mano derecha sobre la presa
            else return;

            var cc = rig.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            rig.transform.position += target - mid;
            Physics.SyncTransforms();
            if (cc) cc.enabled = true;
            Debug.Log($"[SIIN-PRUEBA] manos movidas a {target:F2}");
            Dump();
        }

        // Con el simulador la gravedad hace caer al jugador antes de pulsar G: estos atajos agarran / sueltan
        // por código usando el mismo XRInteractionManager que usan las manos reales.
        [MenuItem(M + "Agarrar asa de tirolina con las dos manos", priority = 23)]
        static void GrabZipBoth()
        {
            var zip = Object.FindAnyObjectByType<Zipline>();
            if (zip == null) return;
            foreach (var h in Hands())
                if (!zip.handle.isSelected || !zip.handle.interactorsSelecting.Contains(h))
                    h.interactionManager.SelectEnter((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)h,
                        (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)zip.handle);
            Dump();
        }

        [MenuItem(M + "Soltar mano derecha", priority = 24)]
        static void ReleaseRight() => ReleaseHand(1);

        [MenuItem(M + "Soltar mano izquierda", priority = 25)]
        static void ReleaseLeft() => ReleaseHand(0);

        static void ReleaseHand(int index)
        {
            var hands = Hands();
            if (index >= hands.Length || !hands[index].hasSelection) { Dump(); return; }
            var h = hands[index];
            h.interactionManager.SelectExit((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)h, h.interactablesSelected[0]);
            Dump();
        }

        [MenuItem(M + "Matar al monstruo", priority = 40)]
        static void KillMonster()
        {
            // Si aún no ha empezado el combate, se mata en cuanto empiece (el monstruo sólo puede morir en Combat).
            var gm = GameManager.Instance;
            if (gm != null && gm.Phase != GamePhase.Combat)
            {
                Debug.Log("[SIIN-PRUEBA] El monstruo morirá en cuanto empiece el combate.");
                EditorApplication.update -= KillWhenCombat;
                EditorApplication.update += KillWhenCombat;
                return;
            }
            var app = Object.FindAnyObjectByType<MonsterAppearance>();
            if (app) app.GetComponent<Health>().TakeDamage(10000f, DamageType.Bullet);
            Dump();
        }

        static void KillWhenCombat()
        {
            if (!Application.isPlaying) { EditorApplication.update -= KillWhenCombat; return; }
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase != GamePhase.Combat) return;
            EditorApplication.update -= KillWhenCombat;
            KillMonster();
        }

        [MenuItem(M + "Morir", priority = 41)]
        static void Die()
        {
            PlayerRig.Instance?.Health.TakeDamage(10000f, DamageType.Monster);
            Dump();
        }

        [MenuItem(M + "Volcar estado", true)]
        [MenuItem(M + "Volcar estado dentro de 2 s", true)]
        [MenuItem(M + "Ir a: muro de escalada", true)]
        [MenuItem(M + "Ir a: tirolina", true)]
        [MenuItem(M + "Ir a: entrada de la arena", true)]
        [MenuItem(M + "Ir a: pasillo (pared derecha)", true)]
        [MenuItem(M + "Pulsar JUGAR", true)]
        [MenuItem(M + "Agarre en modo Toggle (simulador)", true)]
        [MenuItem(M + "Colocar manos en la presa o asa más cercana", true)]
        [MenuItem(M + "Agarrar asa de tirolina con las dos manos", true)]
        [MenuItem(M + "Soltar mano derecha", true)]
        [MenuItem(M + "Soltar mano izquierda", true)]
        [MenuItem(M + "Matar al monstruo", true)]
        [MenuItem(M + "Morir", true)]
        static bool OnlyInPlay() => Application.isPlaying;
    }
}
