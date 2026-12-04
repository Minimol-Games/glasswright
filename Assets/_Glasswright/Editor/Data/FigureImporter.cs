using System.IO;
using System.Linq;
using Glasswright.Framework.Content;
using Newtonsoft.Json.Linq;
using Unity.Mathematics;
using UnityEditor;

namespace Glasswright.Editor.Data
{
    /// <summary>
    /// D04 · importa as figuras das peças figurativas extraídas do HTML (Data/Html/common/figures.json: ftq_figPts e
    /// FTQ_FIG_VITRAL) para o <see cref="FigureCatalog"/>. Repetível: importar de novo regrava o mesmo asset
    /// (CONVENCOES §9).
    /// </summary>
    public static class FigureImporter
    {
        public const string JsonPath = "Assets/_Glasswright/Data/Html/common/figures.json";
        public const string AssetPath = "Assets/_Glasswright/Data/FigureCatalog.asset";

        [MenuItem("Glasswright/Data/Import Figures")]
        public static void Import()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<FigureCatalog>(AssetPath);
            if (catalog == null)
            {
                catalog = UnityEngine.ScriptableObject.CreateInstance<FigureCatalog>();
                AssetDatabase.CreateAsset(catalog, AssetPath);
            }
            var (shapes, windows) = Parse(File.ReadAllText(JsonPath));
            catalog.Replace(shapes, windows);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        /// <summary>As figuras e as listas por vitral do JSON, na ordem do arquivo.</summary>
        public static (FigureShapeData[] shapes, WindowFiguresData[] windows) Parse(string json)
        {
            var root = JObject.Parse(json);
            var shapes = ((JObject)root["shapes"]!).Properties().Select(p => new FigureShapeData(p.Name,
                p.Value.Select(q => new double2((double)q[0]!, (double)q[1]!)).ToArray())).ToArray();
            var windows = ((JObject)root["byWindow"]!).Properties().Select(p => new WindowFiguresData(p.Name,
                p.Value.Select(x => (string)x).ToArray())).ToArray();
            return (shapes, windows);
        }
    }
}
