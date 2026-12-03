using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace SIIN.EditorTools
{
    /// <summary>
    /// Genera la escena prototipo completa (blockout con cubos) desde el menú  SIIN > Construir escena prototipo.
    ///
    /// Recorrido (eje +Z):
    ///   z -12..18   Inicio + carrera          (el monstruo empieza detrás, en z = -9)
    ///   z 18..40    Plataformas con huecos    (saltar / teletransporte)
    ///   z 40        Muro de escalada          (ClimbInteractable)
    ///   z 40..62    Nivel superior + obstáculo para saltar
    ///   z 62..93    Tirolina sobre el abismo
    ///   z 90..104   Pasillo final → puerta de la arena
    ///   z 104..134  ARENA (fase 2)
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const string Root = "Assets";
        const string SceneFolder = Root + "/Scene";
        const string ScenePath = SceneFolder + "/SIIN_Prototype.unity";
        const string MatFolder = Root + "/Materials";
        const int IgnoreRaycastLayer = 2;
        /// <summary>Escala vertical del decorado (paredes, columnas, arcos): x1.25 para que sobre altura a una persona media.</summary>
        const float VScale = 1.25f;
        /// <summary>Altura de los muros (pasillo y arena) con el decorado escalado.</summary>
        const float WallTop = 8f * VScale;
        /// <summary>Alto del hueco de la puerta de la arena (arco Wall Doorway escalado).</summary>
        const float DoorHeight = 3.3f * VScale;

        static readonly Color FogColor = new Color(0.07f, 0.055f, 0.045f);

        static InteractionLayerMask teleportLayers;

        // Materiales
        static Material mStone, mStoneDark, mFloor, mHold, mGold, mBeacon, mMonster, mEyes,
                        mWood, mMetal, mRock, mVase, mDoor, mCable, mTorch, mCrate, mTracer,
                        mShadowEyes, mSmoke, mFade;

        [MenuItem("SIIN/Construir escena prototipo", priority = 0)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("SIIN", "La escena " + ScenePath + " ya existe. ¿Sobrescribir?", "Sí", "Cancelar"))
                return;

            Directory.CreateDirectory(SceneFolder);
            Directory.CreateDirectory(MatFolder);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            int tl = InteractionLayerMask.GetMask("Teleport");
            teleportLayers = tl != 0 ? tl : (1 << 31);

            CreateMaterials();
            LoadDungeonKit();
            SetupLighting();

            var level = new GameObject("Level").transform;
            BuildCorridor(level);
            BuildGapsSection(level);
            BuildClimbSection(level);
            BuildZiplineSection(level);
            var door = BuildArena(level, out Transform arenaCenter);
            BuildCollectibles(level);
            BuildCheckpointsAndKillZone(level);
            if (kit) BuildDungeonVisuals(level);
            var beacon = BuildBeacon(level, arenaCenter.position);

            var rig = BuildPlayer();
            var monster = BuildMonster(level, arenaCenter, out MonsterChaser chaser, out MonsterCombatAI combat);
            BuildMonsterPath(level, chaser);

            // Sistemas
            var systems = new GameObject("GameSystems");
            var gm = systems.AddComponent<GameManager>();
            systems.AddComponent<ScoreManager>();
            gm.monsterChaser = chaser;
            gm.monsterCombat = combat;
            gm.arenaDoor = door;

            if (Object.FindAnyObjectByType<XRInteractionManager>() == null)
                new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

            BuildHUD(monster.GetComponent<Health>(), rig);
            BuildScreens(rig);
            BuildSimulator();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = rig;
            Debug.Log("[SIIN] Escena prototipo generada en " + ScenePath);
        }

        // =====================================================================
        //  Materiales e iluminación
        // =====================================================================

        static void CreateMaterials()
        {
            mStone     = Mat("Stone",     new Color(0.56f, 0.48f, 0.37f));
            mStoneDark = Mat("StoneDark", new Color(0.32f, 0.28f, 0.24f));
            mFloor     = Mat("Floor",     new Color(0.45f, 0.40f, 0.33f));
            mHold      = Mat("ClimbHold", new Color(0.85f, 0.45f, 0.10f), new Color(0.4f, 0.15f, 0f));
            mGold      = Mat("Collectible", new Color(1f, 0.8f, 0.2f), new Color(1f, 0.6f, 0.1f) * 1.5f, 0.8f);
            mBeacon    = Mat("Beacon",    new Color(1f, 0.85f, 0.4f), new Color(1f, 0.75f, 0.2f) * 3f);
            mMonster   = Mat("Monster",   new Color(0.55f, 0.08f, 0.08f));
            mEyes      = Mat("MonsterEyes", Color.yellow, new Color(1f, 0.9f, 0f) * 4f);
            mWood      = Mat("Wood",      new Color(0.42f, 0.27f, 0.14f));
            mMetal     = Mat("Metal",     new Color(0.25f, 0.27f, 0.3f), null, 0.7f);
            mRock      = Mat("Rock",      new Color(0.4f, 0.38f, 0.36f));
            mVase      = Mat("Vase",      new Color(0.72f, 0.38f, 0.22f));
            mDoor      = Mat("Door",      new Color(0.35f, 0.25f, 0.12f), null, 0.5f);
            mCable     = Mat("Cable",     new Color(0.1f, 0.1f, 0.1f));
            mTorch     = Mat("Torch",     new Color(1f, 0.5f, 0.1f), new Color(1f, 0.45f, 0.1f) * 3f);
            mCrate     = Mat("AmmoCrate", new Color(0.2f, 0.45f, 0.2f), new Color(0.05f, 0.3f, 0.05f));
            mTracer    = Mat("Tracer",    new Color(0.6f, 0.9f, 1f), new Color(0.5f, 0.9f, 1f) * 4f);
            mShadowEyes = Mat("MonsterShadowEyes", new Color(1f, 0.3f, 0.1f), new Color(1f, 0.25f, 0.05f) * 6f);
            mSmoke     = TransparentMat("MonsterSmoke", "Universal Render Pipeline/Particles/Unlit", new Color(0f, 0f, 0f, 1f), SoftCircleTexture(), 3000);
            mFade      = TransparentMat("ScreenFade", "Universal Render Pipeline/Unlit", new Color(0f, 0f, 0f, 1f), null, 4000);
        }

        static Material Mat(string name, Color color, Color? emission = null, float smoothness = 0.15f)
        {
            string path = $"{MatFolder}/{name}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);

            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Material URP transparente (alpha blend) para humo y fundidos.</summary>
        static Material TransparentMat(string name, string shaderName, Color color, Texture tex, int queue)
        {
            string path = $"{MatFolder}/{name}.mat";
            var shader = Shader.Find(shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (tex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.renderQueue = queue;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Textura de círculo difuminado para las partículas de humo (se guarda en Materials).</summary>
        static Texture2D SoftCircleTexture()
        {
            string path = $"{MatFolder}/SoftCircle.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SoftCircle" };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            AssetDatabase.CreateAsset(tex, path);
            return tex;
        }

        static void SetupLighting()
        {
            var sun = new GameObject("Directional Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.35f;
            sun.color = new Color(1f, 0.85f, 0.7f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.28f, 0.24f, 0.21f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.012f;
            RenderSettings.fogColor = FogColor;
        }

        // =====================================================================
        //  Nivel – Fase 1
        // =====================================================================

        static void BuildCorridor(Transform level)
        {
            var t = Group("Corridor", level);

            // Paredes laterales altas (sin techo para ver la baliza desde lejos)
            // (con el pack de mazmorra los cubos se quedan sólo como colisión invisible)
            HideIfKit(Box("Wall_L", t, new Vector3(-3.25f, 1f, 46f), new Vector3(0.5f, 20f, 117f), mStone));
            HideIfKit(Box("Wall_R", t, new Vector3(3.25f, 1f, 46f), new Vector3(0.5f, 20f, 117f), mStone));
            HideIfKit(Box("Wall_Back", t, new Vector3(0f, 1f, -12.25f), new Vector3(7f, 20f, 0.5f), mStone));
            if (kit) return; // columnas, vigas y antorchas las pone BuildDungeonVisuals

            // Columnas y vigas cada 8 m (estética templo)
            for (float z = -8f; z < 100f; z += 8f)
            {
                Box("Pillar_L", t, new Vector3(-2.85f, 0.5f, z), new Vector3(0.6f, 17f, 0.8f), mStoneDark);
                Box("Pillar_R", t, new Vector3(2.85f, 0.5f, z), new Vector3(0.6f, 17f, 0.8f), mStoneDark);
                Box("Beam", t, new Vector3(0f, 8.8f, z), new Vector3(6.5f, 0.6f, 0.8f), mStoneDark);
            }

            // Antorchas (emisivas) + algunas luces reales
            int i = 0;
            for (float z = -4f; z < 100f; z += 12f, i++)
            {
                float y = z > 40f && z < 62f ? 6.5f : 2.5f;
                Box("Torch_L", t, new Vector3(-2.9f, y, z), new Vector3(0.2f, 0.4f, 0.2f), mTorch, collider: false);
                Box("Torch_R", t, new Vector3(2.9f, y, z), new Vector3(0.2f, 0.4f, 0.2f), mTorch, collider: false);
                if (i % 2 == 0) PointLight(t, new Vector3(0f, y + 0.5f, z), new Color(1f, 0.6f, 0.3f), 14f, 2.5f);
            }
        }

        static void BuildGapsSection(Transform level)
        {
            var t = Group("Section1_RunAndJump", level);
            Floor("Floor_Start", t, -12f, 18f, 0f);
            // hueco 18 → 20
            Floor("Floor_A", t, 20f, 26f, 0f);
            // hueco 26 → 28.5
            Floor("Floor_B", t, 28.5f, 40f, 0f);

            // Repisa lateral con premio (hay que saltar)
            Box("SideLedge", t, new Vector3(2.3f, 1.05f, 23f), new Vector3(1.4f, 0.3f, 1.6f), mStoneDark, teleport: true);
        }

        static void BuildClimbSection(Transform level)
        {
            var t = Group("Section2_Climb", level);

            // Bloque macizo: su cara frontal (z = 40) es el muro de escalada
            HideIfKit(Box("ClimbBlock", t, new Vector3(0f, 2.125f, 51f), new Vector3(6f, 4.25f, 22f), mStone));
            Floor("Floor_Upper", t, 40f, 62f, 4.5f);

            // Presas de escalada
            var holds = Group("ClimbHolds", t);
            int row = 0;
            for (float y = 0.9f; y <= 4.2f; y += 0.5f, row++)
            {
                float offset = (row % 2 == 0) ? 0f : 0.4f;
                for (float x = -1.6f; x <= 1.61f; x += 0.8f)
                    Hold(holds, new Vector3(x + offset - 0.2f, y, 39.88f), new Vector3(0.3f, 0.15f, 0.25f));
            }
            // Presas en el borde superior para "subirse" encima
            for (float x = -1.2f; x <= 1.21f; x += 1.2f)
                Hold(holds, new Vector3(x, 4.58f, 40.35f), new Vector3(0.5f, 0.12f, 0.25f));

            // Obstáculo para saltar en el nivel superior
            Box("JumpObstacle", t, new Vector3(0f, 4.8f, 50f), new Vector3(6f, 0.6f, 0.6f), mStoneDark);
        }

        static void Hold(Transform parent, Vector3 pos, Vector3 size)
        {
            var h = Box("Hold", parent, pos, size, mHold);
            var climb = h.AddComponent<ClimbInteractable>();
            // Por defecto mide la distancia al CENTRO de la presa con un máximo de 0,1 m: una mano que toca
            // la cara frontal queda fuera y no se puede agarrar. Medimos contra el volumen del collider.
            climb.distanceCalculationMode = XRBaseInteractable.DistanceCalculationMode.ColliderVolume;
            climb.maxInteractionDistance = 0.15f;
            // ClimbInteractable añade un Rigidbody: si no es cinemático las presas caen al suelo al dar a Play
            var rb = h.GetComponent<Rigidbody>();
            if (rb == null) rb = h.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        static void BuildZiplineSection(Transform level)
        {
            var t = Group("Section3_Zipline", level);

            // Asa a ~0,6 m sobre los ojos (1,65 m) del nivel superior (suelo a 4,5 m)
            Vector3 start = new Vector3(0f, 6.7f, 61.4f);
            Vector3 end = new Vector3(0f, 2.5f, 93f);

            // Pórticos
            Box("Post_Start_L", t, new Vector3(-1.4f, 5.85f, 61.6f), new Vector3(0.25f, 2.7f, 0.25f), mWood);
            Box("Post_Start_R", t, new Vector3(1.4f, 5.85f, 61.6f), new Vector3(0.25f, 2.7f, 0.25f), mWood);
            Box("Beam_Start", t, new Vector3(0f, 7.1f, 61.6f), new Vector3(3.1f, 0.25f, 0.25f), mWood);
            Box("Post_End_L", t, new Vector3(-1.4f, 1.6f, 93.6f), new Vector3(0.25f, 3.2f, 0.25f), mWood);
            Box("Post_End_R", t, new Vector3(1.4f, 1.6f, 93.6f), new Vector3(0.25f, 3.2f, 0.25f), mWood);
            Box("Beam_End", t, new Vector3(0f, 3.1f, 93.6f), new Vector3(3.1f, 0.25f, 0.25f), mWood);

            var zipGo = new GameObject("Zipline");
            zipGo.transform.SetParent(t, false);
            var zip = zipGo.AddComponent<Zipline>();
            zip.speed = 6f; // movimiento no controlado por el usuario: velocidad moderada + viñeta

            zip.startPoint = new GameObject("StartPoint").transform;
            zip.startPoint.SetParent(zipGo.transform, false);
            zip.startPoint.position = start;
            zip.endPoint = new GameObject("EndPoint").transform;
            zip.endPoint.SetParent(zipGo.transform, false);
            zip.endPoint.position = end;

            var cable = zipGo.AddComponent<LineRenderer>();
            cable.sharedMaterial = mCable;
            cable.widthMultiplier = 0.03f;
            cable.positionCount = 2;
            cable.useWorldSpace = true;
            cable.SetPosition(0, start + Vector3.up * 0.1f);
            cable.SetPosition(1, end + Vector3.up * 0.1f);
            cable.shadowCastingMode = ShadowCastingMode.Off;
            zip.cable = cable;

            // Asa con dos pinzas (una por mano). El interactable admite selección múltiple:
            // se puede agarrar con una o con las dos manos y sólo se cae al soltar las dos.
            var handle = new GameObject("ZiplineHandle");
            handle.transform.SetParent(zipGo.transform, false);
            handle.transform.position = start;
            Child(handle.transform, "Trolley", PrimitiveType.Cube, new Vector3(0f, 0.18f, 0f), new Vector3(0.12f, 0.14f, 0.3f), mMetal, false);
            Child(handle.transform, "Bar", PrimitiveType.Cube, Vector3.zero, new Vector3(0.7f, 0.05f, 0.05f), mMetal);
            var grips = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                var grip = Child(handle.transform, side < 0 ? "Pinza_L" : "Pinza_R", PrimitiveType.Cube,
                    new Vector3(0.22f * side, 0f, 0f), new Vector3(0.16f, 0.09f, 0.09f), mHold);
                grip.GetComponent<BoxCollider>().size = new Vector3(1.4f, 2.2f, 2.2f); // más fácil de agarrar
                grips.Add(grip.transform);
            }
            var simple = handle.AddComponent<XRSimpleInteractable>();
            simple.selectMode = InteractableSelectMode.Multiple;
            simple.distanceCalculationMode = XRBaseInteractable.DistanceCalculationMode.ColliderVolume;
            var hrb = handle.AddComponent<Rigidbody>();
            hrb.isKinematic = true;
            hrb.useGravity = false;
            zip.handle = simple;
            zip.grips = grips.ToArray();

            // Suelo de llegada
            Floor("Floor_End", Group("Section4_FinalRun", level), 90f, 104f, 0f);
        }

        static void BuildCollectibles(Transform level)
        {
            var t = Group("Collectibles", level);
            Vector3[] positions =
            {
                new Vector3(-1.5f, 1.2f, 8f),
                new Vector3(0f, 1.6f, 19f),     // sobre el primer hueco (saltando)
                new Vector3(2.3f, 1.7f, 23f),   // repisa lateral
                new Vector3(0f, 1.6f, 27.2f),   // sobre el segundo hueco
                new Vector3(-2.2f, 1.2f, 34f),
                new Vector3(2.3f, 2.8f, 39.6f), // en el muro de escalada
                new Vector3(-2f, 5.7f, 46f),
                new Vector3(0f, 6.1f, 50f),     // encima del obstáculo
                new Vector3(0.7f, 5.1f, 72f),   // junto al cable de la tirolina
                new Vector3(-0.7f, 3.9f, 82f),  // junto al cable de la tirolina
                new Vector3(2f, 1.2f, 98f),
            };
            foreach (var p in positions)
            {
                var c = Box("Collectible", t, p, Vector3.one * 0.22f, mGold);
                c.transform.rotation = Quaternion.Euler(45f, 0f, 45f);
                c.GetComponent<BoxCollider>().size = Vector3.one * 1.8f; // más fácil de recoger
                c.layer = IgnoreRaycastLayer;
                c.AddComponent<Collectible>();
            }
        }

        static void BuildCheckpointsAndKillZone(Transform level)
        {
            var t = Group("Checkpoints", level);
            MakeCheckpoint(t, new Vector3(0f, 0f, 1f), 0);
            MakeCheckpoint(t, new Vector3(0f, 0f, 36f), 2);
            MakeCheckpoint(t, new Vector3(0f, 4.5f, 57f), 4);
            MakeCheckpoint(t, new Vector3(0f, 0f, 95f), 5);

            var kz = TriggerBox("KillZone", level, new Vector3(0f, -7f, 60f), new Vector3(80f, 2f, 220f));
            kz.AddComponent<KillZone>();
        }

        static void MakeCheckpoint(Transform parent, Vector3 feetPos, int monsterWaypoint)
        {
            var cp = TriggerBox("Checkpoint", parent, feetPos + Vector3.up * 1.5f, new Vector3(6f, 3f, 2f));
            // El checkpoint guarda la posición de los pies: movemos el collider hacia arriba
            cp.transform.position = feetPos;
            cp.GetComponent<BoxCollider>().center = Vector3.up * 1.5f;
            cp.AddComponent<SIIN.Checkpoint>().monsterWaypointIndex = monsterWaypoint;
        }

        static GoalBeacon BuildBeacon(Transform level, Vector3 at)
        {
            var root = Group("GoalBeacon", level);
            root.position = at;

            var pillar = Box("LightPillar", root, at + Vector3.up * 16f, new Vector3(0.5f, 32f, 0.5f), mBeacon, collider: false);
            pillar.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var spinner = Box("Diamond", root, at + Vector3.up * 12f, Vector3.one * 1.4f, mBeacon, collider: false);
            spinner.transform.rotation = Quaternion.Euler(45f, 0f, 45f);

            var light = PointLight(root, at + Vector3.up * 12f, new Color(1f, 0.8f, 0.4f), 40f, 4f);

            var b = root.gameObject.AddComponent<GoalBeacon>();
            b.beaconLight = light;
            b.spinner = spinner.transform;
            b.glowRenderers = new[] { pillar.GetComponent<Renderer>(), spinner.GetComponent<Renderer>() };
            return b;
        }

        // =====================================================================
        //  Arena – Fase 2
        // =====================================================================

        static ArenaDoor BuildArena(Transform level, out Transform center)
        {
            var t = Group("Arena", level);
            Floor("Arena_Floor", t, 104f, 134f, 0f, -14f, 14f);

            HideIfKit(Box("Arena_Wall_L", t, new Vector3(-14.25f, WallTop * 0.5f, 119f), new Vector3(0.5f, WallTop, 30.5f), mStone));
            HideIfKit(Box("Arena_Wall_R", t, new Vector3(14.25f, WallTop * 0.5f, 119f), new Vector3(0.5f, WallTop, 30.5f), mStone));
            HideIfKit(Box("Arena_Wall_Back", t, new Vector3(0f, WallTop * 0.5f, 134.25f), new Vector3(29f, WallTop, 0.5f), mStone));
            HideIfKit(Box("Arena_Wall_Front_L", t, new Vector3(-8f, WallTop * 0.5f, 104f), new Vector3(12f, WallTop, 0.5f), mStone));
            HideIfKit(Box("Arena_Wall_Front_R", t, new Vector3(8f, WallTop * 0.5f, 104f), new Vector3(12f, WallTop, 0.5f), mStone));
            HideIfKit(Box("Arena_Lintel", t, new Vector3(0f, (DoorHeight + WallTop) * 0.5f, 104f), new Vector3(4f, WallTop - DoorHeight, 0.5f), mStone));

            // Columnas (cobertura)
            foreach (var p in new[] { new Vector3(-7f, 0f, 113f), new Vector3(7f, 0f, 113f), new Vector3(-7f, 0f, 126f), new Vector3(7f, 0f, 126f) })
                HideIfKit(Box("Arena_Pillar", t, p + Vector3.up * WallTop * 0.5f, new Vector3(1.5f, WallTop, 1.5f), mStoneDark));

            // Luces
            if (!kit) foreach (var p in new[] { new Vector3(-10f, 6f, 110f), new Vector3(10f, 6f, 110f), new Vector3(-10f, 6f, 128f), new Vector3(10f, 6f, 128f) })
            {
                Box("Arena_Torch", t, p, new Vector3(0.3f, 0.5f, 0.3f), mTorch, collider: false);
                PointLight(t, p + Vector3.down * 0.5f, new Color(1f, 0.6f, 0.3f), 18f, 3f);
            }

            // Puerta (empieza levantada, baja al empezar el combate)
            var doorGo = Box("Arena_Door", level, new Vector3(0f, DoorHeight * 1.5f, 103.65f), new Vector3(4f, DoorHeight, 0.3f), mDoor);
            var door = doorGo.AddComponent<ArenaDoor>();
            door.openLocalPosition = new Vector3(0f, DoorHeight * 1.5f, 103.65f);   // levantada, tapando la pared de encima
            door.closedLocalPosition = new Vector3(0f, DoorHeight * 0.5f, 103.65f); // cierra el hueco de la puerta

            var entry = TriggerBox("ArenaEntryTrigger", t, new Vector3(0f, 1.5f, 109f), new Vector3(28f, 3f, 4f));
            entry.AddComponent<ArenaEntryTrigger>();

            center = new GameObject("ArenaCenter").transform;
            center.SetParent(t, false);
            center.position = new Vector3(0f, 0f, 120f);

            BuildArenaProps(t);
            return door;
        }

        static void BuildArenaProps(Transform arena)
        {
            var t = Group("Props", arena);

            // Pedestales con armas junto a la entrada
            Box("Pedestal_Gun", t, new Vector3(-3.5f, 0.5f, 109.5f), new Vector3(0.8f, 1f, 0.8f), mStoneDark);
            Box("Pedestal_Club", t, new Vector3(3.5f, 0.5f, 109.5f), new Vector3(0.8f, 1f, 0.8f), mStoneDark);
            BuildBlaster(t, new Vector3(-3.5f, 1.15f, 109.5f));
            BuildClub(t, new Vector3(3.5f, 1.05f, 109.5f));

            // Cajas de munición
            MakeAmmoCrate(t, new Vector3(-12.5f, 0f, 120f));
            MakeAmmoCrate(t, new Vector3(12.5f, 0f, 128f));

            // Piedras
            Vector3[] rocks =
            {
                new Vector3(-5f, 0.3f, 108f), new Vector3(5f, 0.3f, 108f), new Vector3(-11f, 0.3f, 112f),
                new Vector3(11f, 0.3f, 114f), new Vector3(-6f, 0.3f, 118f), new Vector3(6f, 0.3f, 120f),
                new Vector3(-11f, 0.3f, 130f), new Vector3(10f, 0.3f, 131f), new Vector3(0f, 0.3f, 128f),
            };
            foreach (var p in rocks)
                MakeThrowable("Rock", PrimitiveType.Sphere, p, Vector3.one * Random.Range(0.22f, 0.32f), mRock, 1.5f, t);

            // Antigüedades: jarrones y bustos
            foreach (var p in new[] { new Vector3(-12.5f, 0f, 108f), new Vector3(12.5f, 0f, 108f), new Vector3(-12.5f, 0f, 132f), new Vector3(12.5f, 0f, 132f) })
            {
                Box("Plinth", t, p + Vector3.up * 0.4f, new Vector3(0.7f, 0.8f, 0.7f), mStoneDark);
                MakeThrowable("Vase", PrimitiveType.Cylinder, p + Vector3.up * 1.05f, new Vector3(0.28f, 0.22f, 0.28f), mVase, 1f, t);
            }
            MakeThrowable("Bust", PrimitiveType.Cube, new Vector3(-7f, 0.2f, 116f), new Vector3(0.3f, 0.4f, 0.3f), mStoneDark, 2.5f, t);
            MakeThrowable("Bust", PrimitiveType.Cube, new Vector3(7f, 0.2f, 123f), new Vector3(0.3f, 0.4f, 0.3f), mStoneDark, 2.5f, t);
        }

        static void MakeAmmoCrate(Transform parent, Vector3 feet)
        {
            var crate = Box("AmmoCrate", parent, feet + Vector3.up * 0.4f, new Vector3(0.8f, 0.8f, 0.8f), mCrate);
            var trig = new GameObject("AmmoTrigger");
            trig.layer = IgnoreRaycastLayer;
            trig.transform.SetParent(crate.transform, false);
            var bc = trig.AddComponent<BoxCollider>();
            // 1,8 m reales: el collider hereda la escala de la caja (0,8), así que se compensa.
            // (Probado jugando: con 1,8 a secas la zona era de 1,44 m y costaba recargar.)
            bc.size = Vector3.one * (1.8f / 0.8f);
            bc.isTrigger = true;
            trig.AddComponent<SIIN.AmmoCrate>();
        }

        static GameObject MakeThrowable(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material m, float mass, Transform parent)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = true;
            grab.useDynamicAttach = true;

            go.AddComponent<SIIN.Throwable>();
            return go;
        }

        static void BuildBlaster(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Blaster");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, 0f, 0f);

            Child(root.transform, "Body", PrimitiveType.Cube, new Vector3(0f, 0f, 0.02f), new Vector3(0.06f, 0.09f, 0.3f), mMetal);
            Child(root.transform, "Barrel", PrimitiveType.Cube, new Vector3(0f, 0.015f, 0.2f), new Vector3(0.035f, 0.035f, 0.12f), mStoneDark);
            var grip = Child(root.transform, "Grip", PrimitiveType.Cube, new Vector3(0f, -0.09f, -0.07f), new Vector3(0.045f, 0.14f, 0.06f), mWood);
            grip.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            var grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;

            var attach = new GameObject("Attach").transform;
            attach.SetParent(root.transform, false);
            attach.localPosition = new Vector3(0f, -0.07f, -0.07f);
            grab.attachTransform = attach;

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root.transform, false);
            muzzle.localPosition = new Vector3(0f, 0.015f, 0.27f);

            var tracerGo = new GameObject("Tracer");
            tracerGo.transform.SetParent(root.transform, false);
            var lr = tracerGo.AddComponent<LineRenderer>();
            lr.sharedMaterial = mTracer;
            lr.widthMultiplier = 0.015f;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.enabled = false;

            var blaster = root.AddComponent<VRBlaster>();
            blaster.muzzle = muzzle;
            blaster.tracer = lr;
        }

        static void BuildClub(Transform parent, Vector3 pos)
        {
            var root = new GameObject("Club");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, 0f, 90f); // tumbada sobre el pedestal

            Child(root.transform, "Handle", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.05f, 0.35f, 0.05f), mWood);
            var head = Child(root.transform, "Head", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f), new Vector3(0.16f, 0.3f, 0.16f), mStoneDark);

            var hitbox = new GameObject("Hitbox");
            hitbox.layer = IgnoreRaycastLayer;
            hitbox.transform.SetParent(head.transform, false);
            var hb = hitbox.AddComponent<BoxCollider>();
            hb.size = Vector3.one * 1.3f;
            hb.isTrigger = true;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 1.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;

            var attach = new GameObject("Attach").transform;
            attach.SetParent(root.transform, false);
            attach.localPosition = new Vector3(0f, -0.25f, 0f);
            attach.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.back); // la maza apunta hacia delante de la mano
            grab.attachTransform = attach;

            hitbox.AddComponent<MeleeWeapon>().grab = grab;
        }

        // =====================================================================
        //  Monstruo
        // =====================================================================

        static GameObject BuildMonster(Transform level, Transform arenaCenter, out MonsterChaser chaser, out MonsterCombatAI combat)
        {
            var root = new GameObject("Monster");
            root.transform.position = new Vector3(0f, 0f, -9f);

            // ---- Forma completa (fase 2): ~2,5 m de alto ----
            const float S = 0.8f; // el modelo de cubos medía 3,1 m
            var full = new GameObject("FullForm").transform;
            full.SetParent(root.transform, false);
            full.localScale = Vector3.one * S;
            var renderers = new List<Renderer>
            {
                Child(full, "Leg_L", PrimitiveType.Cube, new Vector3(-0.35f, 0.5f, 0f), new Vector3(0.45f, 1f, 0.5f), mMonster, false).GetComponent<Renderer>(),
                Child(full, "Leg_R", PrimitiveType.Cube, new Vector3(0.35f, 0.5f, 0f), new Vector3(0.45f, 1f, 0.5f), mMonster, false).GetComponent<Renderer>(),
                Child(full, "Body", PrimitiveType.Cube, new Vector3(0f, 1.65f, 0f), new Vector3(1.4f, 1.3f, 0.9f), mMonster, false).GetComponent<Renderer>(),
                Child(full, "Head", PrimitiveType.Cube, new Vector3(0f, 2.7f, 0.1f), new Vector3(0.9f, 0.8f, 0.8f), mMonster, false).GetComponent<Renderer>(),
                Child(full, "Arm_L", PrimitiveType.Cube, new Vector3(-0.95f, 1.5f, 0.1f), new Vector3(0.35f, 1.4f, 0.35f), mMonster, false).GetComponent<Renderer>(),
                Child(full, "Arm_R", PrimitiveType.Cube, new Vector3(0.95f, 1.5f, 0.1f), new Vector3(0.35f, 1.4f, 0.35f), mMonster, false).GetComponent<Renderer>(),
            };
            Child(full, "Horn_L", PrimitiveType.Cube, new Vector3(-0.35f, 3.2f, 0.1f), new Vector3(0.12f, 0.35f, 0.12f), mStoneDark, false);
            Child(full, "Horn_R", PrimitiveType.Cube, new Vector3(0.35f, 3.2f, 0.1f), new Vector3(0.12f, 0.35f, 0.12f), mStoneDark, false);
            Child(full, "Eye_L", PrimitiveType.Cube, new Vector3(-0.2f, 2.8f, 0.51f), new Vector3(0.18f, 0.1f, 0.05f), mEyes, false);
            Child(full, "Eye_R", PrimitiveType.Cube, new Vector3(0.2f, 2.8f, 0.51f), new Vector3(0.18f, 0.1f, 0.05f), mEyes, false);

            // ---- Forma de sombra (fase 1): oscuridad + ojos ----
            var shadow = new GameObject("ShadowForm").transform;
            shadow.SetParent(root.transform, false);
            var smoke = MakeSmoke(shadow, "Darkness", new Vector3(0f, 1.3f, 0f), loop: true);
            var eyeL = Child(shadow, "Eye_L", PrimitiveType.Sphere, new Vector3(-0.17f, 2.05f, 0.45f), new Vector3(0.14f, 0.07f, 0.05f), mShadowEyes, false).transform;
            var eyeR = Child(shadow, "Eye_R", PrimitiveType.Sphere, new Vector3(0.17f, 2.05f, 0.45f), new Vector3(0.14f, 0.07f, 0.05f), mShadowEyes, false).transform;
            eyeL.localRotation = Quaternion.Euler(0f, 0f, -12f);
            eyeR.localRotation = Quaternion.Euler(0f, 0f, 12f);
            var eyeLight = PointLight(shadow, root.transform.position + new Vector3(0f, 2.05f, 0.7f), new Color(1f, 0.25f, 0.1f), 4f, 1.5f);

            // Estallido de humo al revelarse en la arena
            var burst = MakeSmoke(root.transform, "RevealBurst", new Vector3(0f, 1.2f, 0f), loop: false);

            var appearance = root.AddComponent<MonsterAppearance>();
            appearance.shadowForm = shadow.gameObject;
            appearance.fullForm = full.gameObject;
            appearance.revealBurst = burst;
            appearance.eyeLight = eyeLight;
            appearance.eyes = new[] { eyeL, eyeR };

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.55f * S, 0f);
            col.size = new Vector3(2.2f, 3.1f, 1.1f) * S;

            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var health = root.AddComponent<Health>();
            health.SetMax(300f);
            health.invulnerable = true; // fase 1: invulnerable

            var throwPoint = new GameObject("ThrowPoint").transform;
            throwPoint.SetParent(root.transform, false);
            throwPoint.localPosition = new Vector3(0.95f, 2.6f, 0.7f) * S;

            chaser = root.AddComponent<MonsterChaser>();
            chaser.speed = 2.6f;       // el jugador anda a 3 m/s y corre a ~4,8 m/s
            chaser.catchUpSpeed = 6f;

            combat = root.AddComponent<MonsterCombatAI>();
            combat.arenaCenter = arenaCenter;
            combat.throwPoint = throwPoint;
            combat.bodyRenderers = renderers.ToArray();
            combat.enabled = false;

            return root;
        }

        /// <summary>Humo negro (partículas) para la forma de sombra del monstruo.</summary>
        static ParticleSystem MakeSmoke(Transform parent, string name, Vector3 localPos, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = loop;
            main.playOnAwake = loop;
            main.duration = loop ? 2f : 0.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(loop ? 1.2f : 1.8f, loop ? 2f : 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(loop ? 0.1f : 1.5f, loop ? 0.4f : 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(loop ? 0.9f : 0.8f, loop ? 1.7f : 1.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0f, 0f, 0f, 0.85f), new Color(0.06f, 0.02f, 0.03f, 0.7f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            main.gravityModifier = loop ? -0.05f : -0.1f;

            var emission = ps.emission;
            emission.rateOverTime = loop ? 28f : 0f;
            if (!loop) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = loop ? 0.6f : 0.9f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mSmoke;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        static void BuildMonsterPath(Transform level, MonsterChaser chaser)
        {
            var path = Group("MonsterPath", level);
            Vector3[] pts =
            {
                new Vector3(0f, 0f, -9f),     // 0 inicio
                new Vector3(0f, 0f, 18f),     // 1
                new Vector3(0f, 0f, 28.5f),   // 2
                new Vector3(0f, 0f, 39.3f),   // 3 pie del muro
                new Vector3(0f, 4.5f, 40.6f), // 4 trepa
                new Vector3(0f, 4.5f, 61.5f), // 5 inicio tirolina
                new Vector3(0f, 0f, 90f),     // 6 salta el abismo
                new Vector3(0f, 0f, 102.5f),  // 7 puerta
                new Vector3(0f, 0f, 106.5f),  // 8 dentro de la arena
            };
            var list = new List<Transform>();
            for (int i = 0; i < pts.Length; i++)
            {
                var w = new GameObject("WP_" + i).transform;
                w.SetParent(path, false);
                w.position = pts[i];
                list.Add(w);
            }
            chaser.waypoints = list.ToArray();
        }

        // =====================================================================
        //  Jugador (XR Origin del Starter Assets de XRI)
        // =====================================================================

        static GameObject BuildPlayer()
        {
            var prefab = FindAsset<GameObject>("\"XR Origin (XR Rig)\" t:Prefab");
            GameObject rig;
            if (prefab != null)
            {
                rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }
            else
            {
                Debug.LogError("[SIIN] No se encontró el prefab 'XR Origin (XR Rig)'. Importa el sample 'Starter Assets' de XR Interaction Toolkit.");
                rig = new GameObject("XR Origin (placeholder)");
                rig.AddComponent<Unity.XR.CoreUtils.XROrigin>();
            }
            rig.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            rig.AddComponent<PlayerRig>(); // añade Health automáticamente
            rig.AddComponent<SprintController>().sprintMultiplier = 1.6f; // ~4,8 m/s
            rig.AddComponent<HeadGuard>(); // la cabeza no atraviesa paredes ni sube/baja sin límite

            // Altura de los ojos de una persona media (1,65 m). Con gafas en modo "Floor" manda la altura real.
            var xrOrigin = rig.GetComponent<Unity.XR.CoreUtils.XROrigin>();
            if (xrOrigin != null) xrOrigin.CameraYOffset = 1.65f;

            // Velocidad de andar: 3 m/s (persecución). Para el mareo: viñeta de confort al moverse.
            var move = rig.GetComponentInChildren<ContinuousMoveProvider>(true);
            if (move != null)
            {
                move.moveSpeed = 3f;
                // Control total en el aire: con el 0,5 por defecto el doble salto sólo cubría ~2,6 m y el
                // segundo hueco (2,5 m) había que saltarlo desde el mismísimo borde (probado jugando).
                move.inAirControlModifier = 1f;
            }

            // Activar salto
            var jump = rig.GetComponentInChildren<JumpProvider>(true);
            if (jump != null)
            {
                jump.gameObject.SetActive(true);
                jump.enabled = true;
            }

            // Manos con guante en lugar de los mandos
            AddHands(rig);

            // Proveedor de tirolina junto al resto de locomociones
            var mediator = rig.GetComponentInChildren<LocomotionMediator>(true);
            var zip = new GameObject("Zipline");
            zip.transform.SetParent(mediator != null ? mediator.transform : rig.transform, false);
            var zipProvider = zip.AddComponent<ZiplineProvider>();

            // Hitbox del cuerpo
            var hitbox = new GameObject("PlayerHitbox");
            hitbox.layer = IgnoreRaycastLayer;
            hitbox.transform.SetParent(rig.transform, false);
            hitbox.AddComponent<Rigidbody>();
            hitbox.AddComponent<CapsuleCollider>();
            hitbox.AddComponent<PlayerHitbox>();

            // Cámara: fondo del color de la niebla
            var cam = rig.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = FogColor;
                cam.farClipPlane = 300f;
                cam.nearClipPlane = 0.02f;
                AddComfortVignette(cam.transform, move, zipProvider);
                AddScreenFader(cam.transform);
            }

            // Input Action Manager (habilita las acciones de XRI)
            if (Object.FindAnyObjectByType<InputActionManager>() == null)
            {
                var actions = FindAsset<InputActionAsset>("\"XRI Default Input Actions\" t:InputActionAsset");
                var iam = new GameObject("Input Action Manager").AddComponent<InputActionManager>();
                if (actions != null) iam.actionAssets = new List<InputActionAsset> { actions };
            }

            return rig;
        }

        const string HandsPrefabPath = "Assets/PolyOne/Free VR Hands/Prefabs/Free Pack - VR Hands ( Rigged ).prefab";
        const string HandsTexturePath = "Assets/PolyOne/Free VR Hands/Texture/T_VRHands_Base_color.png";

        /// <summary>
        /// Sustituye el modelo de cada mando por una mano (asset Free VR Hands) con material de guante de cuero,
        /// más acorde con la temática (explorador en un templo). Si falta el asset se quedan los mandos.
        /// </summary>
        static void AddHands(GameObject rig)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HandsPrefabPath);
            if (prefab == null) { Debug.LogWarning("[SIIN] No está el asset Free VR Hands: se quedan los mandos."); return; }

            var glove = Mat("Guantes", new Color(0.36f, 0.23f, 0.14f), null, 0.3f);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(HandsTexturePath);
            if (tex != null && glove.HasProperty("_BaseMap")) glove.SetTexture("_BaseMap", tex);
            EditorUtility.SetDirty(glove);

            foreach (bool left in new[] { true, false })
            {
                string side = left ? "Left" : "Right";
                Transform controller = FindDeep(rig.transform, side + " Controller");
                if (controller == null) continue;

                Transform visual = FindDeep(controller, side + " Controller Visual");
                if (visual != null) visual.gameObject.SetActive(false);

                var hand = new GameObject(side + " Hand").transform;
                hand.SetParent(controller, false);
                var model = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
                model.name = "Modelo";
                model.SetParent(hand, false);
                foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    r.sharedMaterial = glove;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.updateWhenOffscreen = true;
                }

                var hv = hand.gameObject.AddComponent<HandVisual>();
                hv.isLeft = left;
                hv.model = model;
                hv.interactor = controller.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.NearFarInteractor>(true);
            }
        }

        // =====================================================================
        //  HUD
        // =====================================================================

        /// <summary>
        /// Viñeta de confort (oscurece los laterales) mientras el jugador se desplaza con el joystick
        /// y, más fuerte, en la tirolina, que es un movimiento que el usuario no controla (Tema 4).
        /// </summary>
        /// <summary>Quad negro delante de la cámara para los fundidos (inicio, reinicio).</summary>
        static void AddScreenFader(Transform camera)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ScreenFader";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(camera, false);
            quad.transform.localPosition = new Vector3(0f, 0f, 0.06f);
            quad.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            var r = quad.GetComponent<Renderer>();
            r.sharedMaterial = mFade;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            quad.AddComponent<ScreenFader>();
        }

        static void AddComfortVignette(Transform camera, LocomotionProvider move, LocomotionProvider zipline)
        {
            var prefab = FindAsset<GameObject>("TunnelingVignette t:Prefab");
            if (prefab == null) { Debug.LogWarning("[SIIN] No se encontró el prefab TunnelingVignette."); return; }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, camera);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var ctrl = go.GetComponent<TunnelingVignetteController>();
            if (ctrl == null) return;
            ctrl.locomotionVignetteProviders = new List<LocomotionVignetteProvider>();
            if (move != null)
                ctrl.locomotionVignetteProviders.Add(new LocomotionVignetteProvider { locomotionProvider = move, enabled = true });
            if (zipline != null)
                ctrl.locomotionVignetteProviders.Add(new LocomotionVignetteProvider
                {
                    locomotionProvider = zipline,
                    enabled = true,
                    overrideDefaultParameters = true,
                    overrideParameters = new VignetteParameters { apertureSize = 0.55f, featheringEffect = 0.25f },
                });
        }

        /// <summary>
        /// Interfaz: estado en la muñeca izquierda (tipo reloj) y avisos fijos en el mundo.
        /// Siguiendo el Tema 4, ningún texto va pegado a la cabeza.
        /// </summary>
        static void BuildHUD(Health monsterHealth, GameObject rig)
        {
            var hud = new GameObject("HUD");
            var h = hud.AddComponent<GameHUD>();
            h.monsterHealth = monsterHealth;

            var messageRoot = new GameObject("MessagePanel").transform;
            messageRoot.SetParent(hud.transform, false);
            messageRoot.position = new Vector3(0f, 1.6f, 2.2f);
            h.messageRoot = messageRoot;
            h.messageText = Text(messageRoot, "Message", Vector3.zero, 0.6f, new Vector2(2.2f, 1f), new Color(1f, 0.9f, 0.6f));

            // Reloj de muñeca en el mando izquierdo
            Transform left = rig != null ? FindDeep(rig.transform, "Left Controller") : null;
            Transform wrist = new GameObject("WristDisplay").transform;
            wrist.SetParent(left != null ? left : hud.transform, false);
            wrist.localPosition = new Vector3(0f, 0.05f, -0.03f);
            wrist.localRotation = Quaternion.Euler(45f, 0f, 0f);
            h.statusText = Text(wrist, "Status", Vector3.zero, 0.12f, new Vector2(0.32f, 0.16f), Color.white);
            if (left == null) Debug.LogWarning("[SIIN] No se encontró 'Left Controller' en el XR Origin; el reloj de muñeca queda suelto.");
        }

        // =====================================================================
        //  Pantallas de inicio / victoria / derrota (UI en World Space)
        // =====================================================================

        static readonly Color PanelColor = new Color(0.08f, 0.06f, 0.05f, 0.97f);
        static readonly Color ButtonColor = new Color(0.55f, 0.32f, 0.08f, 1f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.4f);

        static void BuildScreens(GameObject rig)
        {
            // EventSystem con el módulo de XRI (rayos de los mandos + ratón)
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<XRUIInputModule>();
            }

            Camera cam = rig != null ? rig.GetComponentInChildren<Camera>(true) : null;
            var root = new GameObject("GameScreens");
            var screens = root.AddComponent<GameScreens>();

            // ---- Inicio: delante del punto de salida ----
            var start = MakeCanvas("StartScreen", root.transform, cam, new Vector2(1000f, 640f));
            start.transform.position = new Vector3(0f, 1.75f, 2.6f);
            Panel(start.transform, PanelColor);
            UIText(start.transform, "Title", "LA HUIDA DEL TEMPLO", 70, Gold, new Vector2(0f, 220f), new Vector2(940f, 120f), FontStyles.Bold);
            UIText(start.transform, "Story", "Un monstruo despierta en la oscuridad del templo.\nHuye por el pasillo, llega a la arena... y enfréntate a él.", 40,
                Color.white, new Vector2(0f, 95f), new Vector2(900f, 110f), FontStyles.Normal);
            UIText(start.transform, "Controls",
                "Joystick izq.: andar (clic = correr) · A: saltar · Grip: agarrar/escalar/tirolina · Gatillo: disparar\n" +
                "Simulador: Tab/[ ] mandos · G agarrar · T gatillo · 1 saltar · 3 correr",
                30, new Color(0.85f, 0.8f, 0.7f), new Vector2(0f, -25f), new Vector2(940f, 100f), FontStyles.Normal);
            screens.playButton = UIButton(start.transform, "PlayButton", "JUGAR", new Vector2(0f, -190f), new Vector2(380f, 110f));
            UIText(start.transform, "Hint", "Apunta con el rayo y pulsa el gatillo  (o Enter)", 24, new Color(0.7f, 0.65f, 0.55f),
                new Vector2(0f, -280f), new Vector2(900f, 40f), FontStyles.Italic);
            screens.startPanel = start;

            // ---- Fin de partida (victoria / derrota): se coloca delante del jugador al aparecer ----
            var end = MakeCanvas("EndScreen", root.transform, cam, new Vector2(1000f, 700f));
            screens.endBackground = Panel(end.transform, PanelColor);
            screens.endTitle = UIText(end.transform, "Title", "¡VICTORIA!", 96, Gold, new Vector2(0f, 250f), new Vector2(940f, 130f), FontStyles.Bold);
            screens.endBody = UIText(end.transform, "Body", "Resumen", 44, Color.white, new Vector2(0f, 20f), new Vector2(900f, 320f), FontStyles.Normal);
            screens.retryButton = UIButton(end.transform, "RetryButton", "REINTENTAR", new Vector2(-220f, -250f), new Vector2(380f, 110f));
            screens.menuButton = UIButton(end.transform, "MenuButton", "MENÚ", new Vector2(220f, -250f), new Vector2(380f, 110f));
            screens.endPanel = end;
            end.SetActive(false);
        }

        static GameObject MakeCanvas(string name, Transform parent, Camera cam, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 4f;
            go.AddComponent<GraphicRaycaster>();             // ratón (pruebas en el editor)
            go.AddComponent<TrackedDeviceGraphicRaycaster>(); // rayos de los mandos / simulador
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localScale = Vector3.one * 0.0016f; // 1000 px = 1,6 m
            return go;
        }

        static Image Panel(Transform canvas, Color c)
        {
            var go = new GameObject("Background", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.color = c;
            return img;
        }

        static TextMeshProUGUI UIText(Transform parent, string name, string text, float size, Color color, Vector2 pos, Vector2 rect, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = rect;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        static Button UIButton(Transform parent, string name, string label, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = ButtonColor;
            var b = go.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1f, 0.8f, 0.5f);
            colors.pressedColor = new Color(0.8f, 0.5f, 0.2f);
            b.colors = colors;
            UIText(go.transform, "Label", label, 48, Color.white, Vector2.zero, size, FontStyles.Bold);
            return b;
        }

        static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        /// <summary>
        /// XR Interaction Simulator (teclado y ratón) para probar sin gafas.
        /// Se desactiva solo si se detectan unas gafas reales (Quest 2 por Meta Horizon Link).
        /// </summary>
        static void BuildSimulator()
        {
            var prefab = FindAsset<GameObject>("\"XR Interaction Simulator\" t:Prefab");
            if (prefab == null) { Debug.LogWarning("[SIIN] No se encontró el prefab XR Interaction Simulator (sample de XRI)."); return; }
            var sim = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            sim.AddComponent<SimulatorAutoDisable>();
            // Con teclado las manos se mueven a 1 m/s por defecto: para escalar a un ritmo parecido al de
            // una persona (y que no te alcance el monstruo sólo por el teclado) se sube a 3 m/s (un brazo real tira más rápido).
            var simulator = sim.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRInteractionSimulator>(true);
            if (simulator != null) simulator.bodyTranslateMultiplier = 15f;
        }

        static TMP_Text Text(Transform parent, string name, Vector3 localPos, float size, Vector2 rect, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var t = go.AddComponent<TextMeshPro>();
            t.rectTransform.sizeDelta = rect;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.text = name;
            return t;
        }

        // =====================================================================
        //  Utilidades
        // =====================================================================

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material m, bool teleport = false, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (teleport)
            {
                var area = go.AddComponent<TeleportationArea>();
                area.interactionLayers = teleportLayers;
            }
            return go;
        }

        /// <summary>Suelo transitable y teletransportable con la cara superior a la altura <paramref name="topY"/>.</summary>
        static GameObject Floor(string name, Transform parent, float zMin, float zMax, float topY, float xMin = -3f, float xMax = 3f)
        {
            return HideIfKit(Box(name, parent,
                new Vector3((xMin + xMax) * 0.5f, topY - 0.25f, (zMin + zMax) * 0.5f),
                new Vector3(xMax - xMin, 0.5f, zMax - zMin), mFloor, teleport: true));
        }

        static GameObject Child(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 scale, Material m, bool keepCollider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject TriggerBox(string name, Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.layer = IgnoreRaycastLayer;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
            bc.isTrigger = true;
            return go;
        }

        static Light PointLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Busca un asset. Si el filtro lleva un nombre entre comillas, prioriza el archivo con ese nombre EXACTO
        /// (p. ej. "XR Interaction Simulator" no debe devolver "XR Interaction Simulator UI").</summary>
        static T FindAsset<T>(string filter) where T : Object
        {
            string exact = null;
            int q0 = filter.IndexOf('"'), q1 = q0 >= 0 ? filter.IndexOf('"', q0 + 1) : -1;
            if (q1 > q0) exact = filter.Substring(q0 + 1, q1 - q0 - 1);
            else exact = filter.Split(' ')[0];

            T fallback = null;
            foreach (var guid in AssetDatabase.FindAssets(filter))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var a = AssetDatabase.LoadAssetAtPath<T>(path);
                if (a == null) continue;
                if (Path.GetFileNameWithoutExtension(path) == exact) return a;
                if (fallback == null) fallback = a;
            }
            return fallback;
        }

        static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
