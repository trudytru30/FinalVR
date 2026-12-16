using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SIIN
{
    /// <summary>
    /// Efectos del disparo de la pistola (todo procedural, sin assets extra):
    ///  - Fogonazo en la boca del cañón (chispas + destello + luz breve) y un poco de humo.
    ///  - Trazadora: una estela corta y brillante que viaja hasta el impacto (no una línea fija).
    ///  - Impacto: chispas y polvo en paredes; salpicadura oscura si le da al monstruo.
    /// </summary>
    public class GunEffects : MonoBehaviour
    {
        [Tooltip("Material de partículas aditivo (brillo).")]
        public Material glowMaterial;
        [Tooltip("Material de partículas con transparencia normal (humo, polvo).")]
        public Material smokeMaterial;

        [Header("Trazadora")]
        public float tracerSpeed = 140f;
        public float tracerLength = 0.7f;
        public float tracerWidth = 0.012f;
        public Color tracerColor = new Color(1f, 0.85f, 0.45f, 1f);

        [Header("Luz del fogonazo")]
        public Color flashColor = new Color(1f, 0.7f, 0.35f);
        public float flashIntensity = 6f;
        public float flashRange = 4f;
        public float flashTime = 0.05f;

        ParticleSystem flash, smoke, sparks, dust, blood;
        Light flashLight;
        readonly Queue<LineRenderer> tracers = new Queue<LineRenderer>();
        Transform muzzleCache;

        public void Init(Transform muzzle)
        {
            if (muzzleCache == muzzle && flash != null) return;
            muzzleCache = muzzle;

            flash = Make("Fogonazo", muzzle, glowMaterial, local: true);
            var m = flash.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2.5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.6f), new Color(1f, 0.55f, 0.15f));
            var sh = flash.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 14f; sh.radius = 0.004f;
            Shrink(flash);

            smoke = Make("Humo", muzzle, smokeMaterial, local: false);
            m = smoke.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
            m.startColor = new Color(0.55f, 0.55f, 0.55f, 0.35f);
            m.gravityModifier = -0.04f;
            sh = smoke.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 20f; sh.radius = 0.005f;
            Grow(smoke, 3f);

            sparks = Make("Chispas", null, glowMaterial, local: false);
            m = sparks.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.5f), new Color(1f, 0.45f, 0.1f));
            m.gravityModifier = 1f;
            sh = sparks.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 40f; sh.radius = 0.01f;
            var r = sparks.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1f;
            Shrink(sparks);

            dust = Make("Polvo", null, smokeMaterial, local: false);
            m = dust.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            m.startColor = new Color(0.45f, 0.4f, 0.32f, 0.45f);
            sh = dust.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 30f; sh.radius = 0.02f;
            Grow(dust, 2f);

            blood = Make("Salpicadura", null, smokeMaterial, local: false);
            m = blood.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.02f, 0.05f, 0.9f), new Color(0.15f, 0.05f, 0.2f, 0.9f));
            m.gravityModifier = 1.2f;
            sh = blood.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.02f;
            Shrink(blood);

            var lightGo = new GameObject("LuzFogonazo");
            lightGo.transform.SetParent(muzzle, false);
            flashLight = lightGo.AddComponent<Light>();
            flashLight.type = LightType.Point;
            flashLight.color = flashColor;
            flashLight.range = flashRange;
            flashLight.intensity = flashIntensity;
            flashLight.shadows = LightShadows.None;
            flashLight.enabled = false;
        }

        /// <summary>Disparo completo: fogonazo + trazadora + impacto (si hubo).</summary>
        public void Shot(Transform muzzle, Vector3 end, bool hit, Vector3 normal, bool flesh)
        {
            Init(muzzle);
            flash.Emit(10);
            var big = new ParticleSystem.EmitParams { startSize = 0.11f, startLifetime = 0.045f, velocity = Vector3.zero, applyShapeToPosition = false };
            flash.Emit(big, 1);
            smoke.Emit(4);
            StartCoroutine(Flash());
            StartCoroutine(Tracer(muzzle.position, end, hit, normal, flesh));
        }

        IEnumerator Flash()
        {
            flashLight.enabled = true;
            yield return new WaitForSeconds(flashTime);
            flashLight.enabled = false;
        }

        IEnumerator Tracer(Vector3 from, Vector3 to, bool hit, Vector3 normal, bool flesh)
        {
            var lr = GetTracer();
            float dist = Vector3.Distance(from, to);
            Vector3 dir = dist > 0.001f ? (to - from) / dist : Vector3.forward;
            float travelled = 0f;
            lr.enabled = true;
            while (travelled < dist + tracerLength)
            {
                travelled += tracerSpeed * Time.deltaTime;
                float head = Mathf.Min(travelled, dist);
                float tail = Mathf.Clamp(travelled - tracerLength, 0f, dist);
                lr.SetPosition(0, from + dir * tail);
                lr.SetPosition(1, from + dir * head);
                if (head >= dist && hit) { Impact(to, normal, flesh); hit = false; }
                yield return null;
            }
            lr.enabled = false;
            tracers.Enqueue(lr);
        }

        void Impact(Vector3 point, Vector3 normal, bool flesh)
        {
            Quaternion rot = Quaternion.LookRotation(normal.sqrMagnitude > 0.01f ? normal : Vector3.up);
            if (flesh)
            {
                blood.transform.SetPositionAndRotation(point, rot);
                blood.Emit(14);
            }
            else
            {
                sparks.transform.SetPositionAndRotation(point + normal * 0.01f, rot);
                sparks.Emit(14);
                dust.transform.SetPositionAndRotation(point + normal * 0.02f, rot);
                dust.Emit(3);
            }
        }

        LineRenderer GetTracer()
        {
            if (tracers.Count > 0) return tracers.Dequeue();
            var go = new GameObject("Trazadora");
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.sharedMaterial = glowMaterial;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCapVertices = 3;
            // Cola fina y transparente, cabeza gruesa y brillante
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(1f, 1f));
            lr.widthMultiplier = tracerWidth;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(tracerColor, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 1f) });
            lr.colorGradient = g;
            lr.enabled = false;
            return lr;
        }

        ParticleSystem Make(string name, Transform parent, Material mat, bool local)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            else go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false;
            m.loop = false;
            m.maxParticles = 200;
            m.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void Shrink(ParticleSystem ps)
        {
            var s = ps.sizeOverLifetime; s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
        }

        static void Grow(ParticleSystem ps, float to)
        {
            var s = ps.sizeOverLifetime; s.enabled = true;
            s.size = new ParticleSystem.MinMaxCurve(to, new AnimationCurve(new Keyframe(0f, 1f / to), new Keyframe(1f, 1f)));
            var c = ps.colorOverLifetime; c.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            c.color = g;
        }
    }
}
