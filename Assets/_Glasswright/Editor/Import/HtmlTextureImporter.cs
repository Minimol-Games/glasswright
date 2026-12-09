using UnityEditor;

namespace Glasswright.Editor.Import
{
    /// <summary>
    /// As texturas tiradas dos canvases do HTML (Art/Textures/Html, por Tools/extract) entram como o canvas as tem: bytes
    /// sRGB crus (sem conversão de cor, os shaders misturam como o canvas), sem mipmaps, sem compressão e sem redimensionar.
    /// Vale só na primeira importação: um ajuste feito depois no Inspector fica.
    /// </summary>
    public sealed class HtmlTextureImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/_Glasswright/Art/Textures/Html/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder) || !assetImporter.importSettingsMissing) return;
            var t = (TextureImporter)assetImporter;
            t.sRGBTexture = false;
            t.mipmapEnabled = false;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.npotScale = TextureImporterNPOTScale.None;
            t.alphaIsTransparency = false;
        }
    }
}
