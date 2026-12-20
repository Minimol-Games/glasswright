using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Glasswright.Editor.LookDev
{
    /// <summary>
    /// Estudo de look (M08) · liga os shaders ocultos do compositor no prefab de estudo e gera uma build de
    /// verificação da cena da visita do Pell fora do projeto (work/LookUnity/M08/Build). Repetível; não muda configurações globais.
    /// </summary>
    public static class LookDevStudyBuild
    {
        private const string Prefab = "Assets/_Glasswright/Prefabs/House/Shop/LookDev/Room_Shop_LookDev.prefab";
        private const string Scene = "Assets/_Glasswright/Scenes/LookDev/House_LookDev_Pell.unity";

        [MenuItem("Glasswright/LookDev/Ligar shaders do compositor")]
        public static void LinkShaders()
        {
            var root = PrefabUtility.LoadPrefabContents(Prefab);
            // Sem referência ao assembly de estudo: procura pelo nome do tipo.
            var comp = System.Linq.Enumerable.First(root.GetComponentsInChildren<MonoBehaviour>(true), m => m != null && m.GetType().Name == "GwLookDevCompositor");
            var so = new SerializedObject(comp);
            so.FindProperty("_aaShader").objectReferenceValue = Shader.Find("Hidden/Glasswright/LookDev/GW_FXAA");
            so.FindProperty("_highlightShader").objectReferenceValue = Shader.Find("Hidden/Glasswright/LookDev/GW_RealceBranco");
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("LookDev: shaders do compositor ligados");
        }

        [MenuItem("Glasswright/LookDev/Build de verificação (visita do Pell)")]
        public static void BuildCheck()
        {
            LinkShaders();
            var outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../work/LookUnity/M08/Build/GlasswrightLookDev.exe"));
            var r = BuildPipeline.BuildPlayer(new[] { Scene }, outDir, BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (r.summary.result != BuildResult.Succeeded) throw new System.Exception("Build falhou: " + r.summary.result);
            Debug.Log("LookDev: build em " + outDir);
        }
    }
}
