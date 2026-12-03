using UnityEditor;
using UnityEngine;

namespace SIIN.EditorTools
{
    /// <summary>
    /// Parte visual con el pack "RPG Dungeon Pack Sample": paredes, suelos, columnas, vigas y antorchas (con su luz).
    /// Las piezas del pack no traen colliders, así que los cubos originales se mantienen como colisión
    /// (y TeleportationArea) con el renderer apagado. Si el pack no está, todo se queda en cubos.
    ///
    /// Medidas del pack (módulos de 4 m):
    ///   Wall / Wall Doorway: plano X = 0, Y 0..4, Z 0..4, mira hacia -X (rotación 0)
    ///   Floor: X -4..0, Z 0..4 en Y = 0
    ///   Column: 1 x 4 x 1, pivote abajo en el centro
    ///   Roof Crossbeam: X -3.96..-0.05 a Y 3.8..4.0
    ///   Torch Holder: antorcha en local (-0.24, 1.5, 2.0) para la pared +X
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        const string KitRoot = "Assets/RPG Dungeon Pack Sample/Prefabs/";

        static bool kit;
        static GameObject pWall, pDoorway, pFloor, pColumn, pBeam, pTorchHolder, pTorchLight;

        static void LoadDungeonKit()
        {
            pWall = Load("Individuals/Wall.prefab");
            pDoorway = Load("Individuals/Wall Doorway.prefab");
            pFloor = Load("Individuals/Floor.prefab");
            pColumn = Load("Individuals/Column.prefab");
            pBeam = Load("Individuals/Roof Crossbeam.prefab");
            pTorchHolder = Load("Individuals/Torch Holder.prefab");
            pTorchLight = Load("Effects/Torch Light.prefab");
            kit = pWall != null && pFloor != null && pColumn != null && pTorchHolder != null && pTorchLight != null;
            if (!kit) Debug.LogWarning("[SIIN] No se encontró 'RPG Dungeon Pack Sample': la escena se genera sólo con cubos.");
        }

        const float TorchLift = 0.7f;

        static GameObject Load(string rel) => AssetDatabase.LoadAssetAtPath<GameObject>(KitRoot + rel);

        static GameObject HideIfKit(GameObject go)
        {
            if (kit) go.GetComponent<Renderer>().enabled = false;
            return go;
        }

        static void BuildDungeonVisuals(Transform level)
        {
            var root = Group("DungeonVisuals", level);

            // ---------------- Pasillo ----------------
            var corridor = Group("Corridor", root);
            float H = 4f * VScale;                                 // alto de cada módulo de pared (5 m)
            float[] corridorTiers = { -H, 0f, H };                 // cubre de -5 a 10 m (los fosos se pierden en la niebla)
            WallRowX(corridor, 3f, true, -12f, 104f, corridorTiers);
            WallRowX(corridor, -3f, false, -12f, 104f, corridorTiers);
            WallRowZ(corridor, -12f, true, -3f, 3f, new[] { 0f, H });  // pared del fondo, mira a +Z

            for (float z = -8f; z < 104f; z += 8f)
            {
                foreach (float y in corridorTiers)
                {
                    Place(pColumn, corridor, new Vector3(-3f, y, z), 0f, new Vector3(1f, VScale, 1f)).AddComponent<BoxCollider>();
                    Place(pColumn, corridor, new Vector3(3f, y, z), 0f, new Vector3(1f, VScale, 1f)).AddComponent<BoxCollider>();
                }
                // Viga en lo alto de los muros (10 m)
                if (pBeam != null) Place(pBeam, corridor, new Vector3(3f, 2f * H - 3.8f * VScale, z), 0f, new Vector3(1.53f, VScale, 1f));
            }

            // Antorchas alternando lados cada 8 m (a la altura del suelo de cada tramo)
            bool right = true;
            for (float z = -4f; z < 104f; z += 8f, right = !right)
            {
                float floorY = (z > 40f && z < 62f) ? 4.5f : 0f;
                Torch(corridor, right, right ? 3f : -3f, z, floorY);
            }

            // ---------------- Suelos ----------------
            var floors = Group("Floors", root);
            FloorTiles(floors, -3f, 3f, -12f, 18f, 0f);
            FloorTiles(floors, -3f, 3f, 20f, 26f, 0f);
            FloorTiles(floors, -3f, 3f, 28.5f, 40f, 0f);
            FloorTiles(floors, -3f, 3f, 40f, 62f, 4.5f);
            FloorTiles(floors, -3f, 3f, 90f, 104f, 0f);
            FloorTiles(floors, -14f, 14f, 104f, 134f, 0f);

            // Cara del muro de escalada (mira hacia el jugador, -Z) y el final del nivel superior
            Place(pWall, root, new Vector3(3f, 0f, 40f), 270f, new Vector3(1f, 4.5f / 4f, 1.5f)).name = "ClimbWallFace";

            // ---------------- Arena ----------------
            var arena = Group("Arena", root);
            float[] arenaTiers = { 0f, H };
            WallRowX(arena, 14f, true, 104f, 134f, arenaTiers);
            WallRowX(arena, -14f, false, 104f, 134f, arenaTiers);
            WallRowZ(arena, 134f, false, -14f, 14f, arenaTiers);     // fondo, mira a -Z

            // Pared de entrada vista desde DENTRO de la arena (mira a +Z), con el hueco de la puerta
            WallRowZ(arena, 104f, true, -14f, -2f, new[] { 0f });
            WallRowZ(arena, 104f, true, 2f, 14f, new[] { 0f });
            WallRowZ(arena, 104f, true, -14f, 14f, new[] { H });
            // ... y vista desde el pasillo (mira a -Z)
            WallRowZ(arena, 104f, false, -3f, -2f, new[] { 0f });
            WallRowZ(arena, 104f, false, 2f, 3f, new[] { 0f });
            WallRowZ(arena, 104f, false, -3f, 3f, new[] { H });
            if (pDoorway != null)
            {
                Place(pDoorway, arena, new Vector3(-2f, 0f, 104.01f), 90f, new Vector3(1f, VScale, 1f)).name = "Doorway_In";
                Place(pDoorway, arena, new Vector3(2f, 0f, 103.99f), 270f, new Vector3(1f, VScale, 1f)).name = "Doorway_Out";
            }

            // Columnas de cobertura (mismas posiciones que los colliders)
            foreach (var p in new[] { new Vector3(-7f, 0f, 113f), new Vector3(7f, 0f, 113f), new Vector3(-7f, 0f, 126f), new Vector3(7f, 0f, 126f) })
            {
                Place(pColumn, arena, p, 0f, new Vector3(1.5f, VScale, 1.5f));
                Place(pColumn, arena, p + Vector3.up * H, 0f, new Vector3(1.5f, VScale, 1.5f));
            }

            // Antorchas de la arena
            foreach (float z in new[] { 110f, 119f, 128f })
            {
                Torch(arena, true, 14f, z, 0f);
                Torch(arena, false, -14f, z, 0f);
            }
        }

        // ------------------------------------------------------------------
        //  Helpers de colocación
        // ------------------------------------------------------------------

        static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, float yRot, Vector3 scale)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yRot, 0f));
            go.transform.localScale = scale;
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
            return go;
        }

        /// <summary>Fila de paredes a lo largo de Z en la posición X dada. plusSide = pared del lado +X (mira a -X).</summary>
        static void WallRowX(Transform parent, float x, bool plusSide, float zMin, float zMax, float[] tiers)
        {
            foreach (float y in tiers)
                for (float z = zMin; z < zMax - 0.01f; z += 4f)
                {
                    float len = Mathf.Min(4f, zMax - z);
                    var scale = new Vector3(1f, VScale, len / 4f);
                    if (plusSide) Place(pWall, parent, new Vector3(x, y, z), 0f, scale);
                    else Place(pWall, parent, new Vector3(x, y, z + len), 180f, scale);
                }
        }

        /// <summary>Fila de paredes a lo largo de X en la posición Z dada. facePlusZ = la cara visible mira a +Z.</summary>
        static void WallRowZ(Transform parent, float z, bool facePlusZ, float xMin, float xMax, float[] tiers)
        {
            foreach (float y in tiers)
                for (float x = xMin; x < xMax - 0.01f; x += 4f)
                {
                    float len = Mathf.Min(4f, xMax - x);
                    var scale = new Vector3(1f, VScale, len / 4f);
                    if (facePlusZ) Place(pWall, parent, new Vector3(x, y, z), 90f, scale);
                    else Place(pWall, parent, new Vector3(x + len, y, z), 270f, scale);
                }
        }

        /// <summary>Losas de suelo (4x4, escaladas para encajar exactamente en el rectángulo).</summary>
        static void FloorTiles(Transform parent, float xMin, float xMax, float zMin, float zMax, float y)
        {
            int nx = Mathf.CeilToInt((xMax - xMin) / 4f - 0.001f);
            int nz = Mathf.CeilToInt((zMax - zMin) / 4f - 0.001f);
            float sx = (xMax - xMin) / (4f * nx);
            float sz = (zMax - zMin) / (4f * nz);
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    Place(pFloor, parent, new Vector3(xMin + (i + 1) * 4f * sx, y, zMin + j * 4f * sz), 0f, new Vector3(sx, 1f, sz));
        }

        /// <summary>Soporte de antorcha del pack + su luz (Torch Light) en la pared +X (rightWall) o -X.</summary>
        static void Torch(Transform parent, bool rightWall, float wallX, float z, float floorY)
        {
            floorY += TorchLift; // antorcha a ~2,2 m del suelo (por encima de la cabeza)
            Vector3 torchPos;
            if (rightWall)
            {
                Place(pTorchHolder, parent, new Vector3(wallX, floorY, z - 2f), 0f, Vector3.one);
                torchPos = new Vector3(wallX - 0.24f, floorY + 1.5f, z);
            }
            else
            {
                Place(pTorchHolder, parent, new Vector3(wallX, floorY, z + 2f), 180f, Vector3.one);
                torchPos = new Vector3(wallX + 0.24f, floorY + 1.5f, z);
            }

            float inward = rightWall ? -0.35f : 0.35f;
            var lightGo = (GameObject)PrefabUtility.InstantiatePrefab(pTorchLight, parent);
            lightGo.transform.position = torchPos + new Vector3(inward, 0.8f, 0f);
            var l = lightGo.GetComponent<Light>();
            if (l != null)
            {
                l.range = 9f;
                l.intensity = 1.6f;
                l.shadows = LightShadows.None; // rendimiento en VR (Tema 4: >= 60 FPS... en Quest 72/90)
            }
        }
    }
}
