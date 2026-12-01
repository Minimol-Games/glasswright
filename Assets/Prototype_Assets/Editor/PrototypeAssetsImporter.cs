// Configuração de importação dos assets de protótipo (pacotes Kenney).
// Aplica os ajustes só na PRIMEIRA importação de cada arquivo (importSettingsMissing),
// então mudanças manuais feitas depois no Inspector são respeitadas.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Glasswright.Editor.PrototypeAssets
{
    public class PrototypeAssetsImporter : AssetPostprocessor
    {
        public const string Root = "Assets/Prototype_Assets/";

        static bool InRoot(string path) => path.Replace('\\', '/').StartsWith(Root);

        // 1 unidade = 1 metro. Building Kit já vem em metros (parede 2 × 2,4 m).
        // Furniture Kit vem 5× maior (parede 12,9, cadeira 4,7) → 0,2.
        // Prototype Kit é grade de 1 unidade (parede 1, figura 0,7, porta 0,8) → 2,5:
        // figura 1,75 m, porta 2 m, parede 2,5 m; grade de 2,5 m.
        // City Kit Roads e Modular Buildings ficam em 1: são escala de maquete
        // (porta de 0,5 m) e encaixam entre si assim; bom para o mapa de Merrowby.
        public static float ScaleFor(string path)
        {
            path = path.Replace('\\', '/');
            if (path.StartsWith(Root + "Kenney_FurnitureKit/")) return 0.2f;
            if (path.StartsWith(Root + "Kenney_PrototypeKit/")) return 2.5f;
            return 1f;
        }

        void OnPreprocessModel()
        {
            if (!InRoot(assetPath) || !assetImporter.importSettingsMissing) return;
            var mi = (ModelImporter)assetImporter;

            // Escala e eixos: remove a rotação -90° do eixo Z-up.
            mi.globalScale = ScaleFor(assetPath);
            mi.useFileScale = true;
            mi.bakeAxisConversion = true;

            // Peças estáticas: nada de rig, animação, câmeras ou luzes.
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
            mi.importConstraints = false;
            mi.importBlendShapes = false;
            mi.importVisibility = false;
            mi.importCameras = false;
            mi.importLights = false;

            // Malha
            mi.isReadable = false;                 // não guarda cópia na CPU
            mi.optimizeMeshPolygons = true;
            mi.optimizeMeshVertices = true;
            mi.weldVertices = true;
            mi.meshCompression = ModelImporterMeshCompression.Off; // malhas pequenas; evita distorcer cantos
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.None; // sem normal maps → sem tangentes
            mi.generateSecondaryUV = false;
            mi.addCollider = false;

            // Materiais: remapeados depois para os materiais compartilhados (ver PrototypeAssetsSetup).
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.materialSearch = ModelImporterMaterialSearch.Local;
        }

        void OnPreprocessTexture()
        {
            if (!InRoot(assetPath) || !assetImporter.importSettingsMissing) return;
            var ti = (TextureImporter)assetImporter;

            // colormap/variation são paletas de cores chapadas: sem mipmap e sem filtro
            // para não "sangrar" uma cor na vizinha a distância.
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.anisoLevel = 0;
            ti.isReadable = false;
            ti.maxTextureSize = 512;
            ti.textureCompression = TextureImporterCompression.Uncompressed; // poucos KB; compressão estragaria a paleta
            ti.alphaSource = TextureImporterAlphaSource.None;
        }
    }

    public static class PrototypeAssetsSetup
    {
        const string MenuPath = "Glasswright/Prototype Assets/Remapear materiais compartilhados";

        // Cada pacote tem uma pasta Materials/. Para cada material embutido no FBX,
        // se existir Materials/<nome>.mat no mesmo pacote, o FBX passa a usá-lo.
        [MenuItem(MenuPath)]
        public static void RemapAll()
        {
            var guids = AssetDatabase.FindAssets("t:Model", new[] { PrototypeAssetsImporter.Root.TrimEnd('/') });
            int changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var guid in guids)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guid);
                    if (RemapModel(path)) changed++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[PrototypeAssets] Materiais remapeados em {changed} de {guids.Length} modelos.");
        }

        public static bool RemapModel(string path)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter mi) return false;
            var matDir = PackMaterialsDir(path);
            if (matDir == null) return false;

            bool dirty = false;
            var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>().Select(m => m.name).Distinct();
            var existingRemaps = mi.GetExternalObjectMap();
            foreach (var name in embedded)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"{matDir}/{name}.mat");
                if (mat == null) continue;
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                if (existingRemaps.TryGetValue(id, out var cur) && cur == mat) continue;
                mi.AddRemap(id, mat);
                dirty = true;
            }
            if (dirty) mi.SaveAndReimport();
            return dirty;
        }

        // Assets/Prototype_Assets/<Pacote>/Models/x.fbx → Assets/Prototype_Assets/<Pacote>/Materials
        static string PackMaterialsDir(string modelPath)
        {
            var rel = modelPath.Substring(PrototypeAssetsImporter.Root.Length);
            var pack = rel.Split('/')[0];
            var dir = PrototypeAssetsImporter.Root + pack + "/Materials";
            return AssetDatabase.IsValidFolder(dir) ? dir : null;
        }
    }
}
