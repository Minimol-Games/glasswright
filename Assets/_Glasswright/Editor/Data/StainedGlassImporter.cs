using System.IO;
using System.Linq;
using Glasswright.Framework.Content;
using Newtonsoft.Json.Linq;
using Unity.Mathematics;
using UnityEditor;

namespace Glasswright.Editor.Data
{
    /// <summary>
    /// D13 · importa os desenhos de vitral extraídos do HTML (Data/Html/common/windows.json, o Z2 da bancada) para o
    /// <see cref="StainedGlassCatalog"/>. Repetível: importar de novo regrava o mesmo asset (CONVENCOES §9).
    /// </summary>
    public static class StainedGlassImporter
    {
        public const string JsonPath = "Assets/_Glasswright/Data/Html/common/windows.json";
        public const string AssetPath = "Assets/_Glasswright/Data/StainedGlassCatalog.asset";

        [MenuItem("Glasswright/Data/Import Stained Glass")]
        public static void Import()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<StainedGlassCatalog>(AssetPath);
            if (catalog == null)
            {
                catalog = UnityEngine.ScriptableObject.CreateInstance<StainedGlassCatalog>();
                AssetDatabase.CreateAsset(catalog, AssetPath);
            }
            catalog.Replace(Parse(File.ReadAllText(JsonPath)));
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Os vitrais do JSON, na ordem do arquivo.</summary>
        public static StainedGlassData[] Parse(string json) =>
            JObject.Parse(json).Properties().Select(p => Window(p.Name, (JObject)p.Value)).ToArray();

        private static StainedGlassData Window(string id, JObject v) =>
            new StainedGlassData(id, (string)v["forma"], (double)v["W"]!, (double)v["H"]!,
                (double)v["largura_chumbo"]!, (bool?)v["v10"]?["fixo"] == true, Points((JArray)v["silhueta"]!),
                ((JArray)v["regioes"]!).Select(r => new StainedGlassRegionData(Points((JArray)r["pts"]!),
                    (string)r["cor"], (string)r["vidro"], (string)r["tag"])).ToArray(),
                ((JArray)v["pintura"] ?? new JArray()).Select(p => new PaintStrokeData((double)p["w"]!,
                    Points((JArray)p["pts"]!))).ToArray());

        private static double2[] Points(JArray pts) =>
            pts.Select(p => new double2((double)p[0]!, (double)p[1]!)).ToArray();
    }
}
