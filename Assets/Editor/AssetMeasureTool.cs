using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SIIN.EditorTools
{
    /// <summary>Vuelca a Temp/siin_asset_bounds.txt las medidas de los prefabs del pack de mazmorra (para encajarlos en el nivel).</summary>
    public static class AssetMeasureTool
    {
        [MenuItem("SIIN/Utilidades/Medir prefabs de mazmorra")]
        public static void Measure()
        {
            var sb = new StringBuilder();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/RPG Dungeon Pack Sample/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                var rends = inst.GetComponentsInChildren<Renderer>();
                Bounds b = rends.Length > 0 ? rends[0].bounds : new Bounds();
                foreach (var r in rends) b.Encapsulate(r.bounds);

                var cols = inst.GetComponentsInChildren<Collider>();
                var lights = inst.GetComponentsInChildren<Light>();
                var ps = inst.GetComponentsInChildren<ParticleSystem>();

                sb.AppendLine($"{path}");
                sb.AppendLine($"  rootScale={prefab.transform.localScale} min={b.min} max={b.max} size={b.size}");
                sb.AppendLine($"  renderers={rends.Length} colliders={cols.Length} ({string.Join(",", System.Array.ConvertAll(cols, c => c.GetType().Name))}) lights={lights.Length} particles={ps.Length}");
                foreach (var l in lights) sb.AppendLine($"  light {l.type} range={l.range} int={l.intensity} color={l.color} localPos={l.transform.localPosition}");
                foreach (Transform c in inst.transform) sb.AppendLine($"  child {c.name} pos={c.localPosition} rot={c.localEulerAngles} scale={c.localScale}");

                Object.DestroyImmediate(inst);
            }
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/siin_asset_bounds.txt", sb.ToString());
            Debug.Log("[SIIN] Medidas escritas en Temp/siin_asset_bounds.txt");
        }
    }
}
