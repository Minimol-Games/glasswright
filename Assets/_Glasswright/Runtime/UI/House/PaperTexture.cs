using Glasswright.Framework.Legibility;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// Um painel de UI Toolkit desenhado numa textura própria que vai na face de uma folha 3D: o canvas dos papéis
    /// da mesa do correio (HTML: en(W, H) + CanvasTexture). Copia as PanelSettings do documento, para o asset do
    /// prefab ficar intacto.
    /// </summary>
    internal sealed class PaperTexture
    {
        private readonly UIDocument _document;
        private readonly PanelSettings _settings;

        public PaperTexture(UIDocument document, Renderer sheet, int width, int height, float pixelRatio, string name)
        {
            _document = document;
            _settings = Object.Instantiate(document.panelSettings);
            _settings.name = "PanelSettings_" + name;
            _settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            _settings.scale = pixelRatio;
            _settings.clearColor = true;
            _settings.colorClearValue = Color.clear;
            // sRGB: o UI Toolkit mistura em linear e grava em sRGB, como na mesa (BenchMatsView).
            Texture = new RenderTexture(Mathf.RoundToInt(width * pixelRatio), Mathf.RoundToInt(height * pixelRatio),
                GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.D24_UNorm_S8_UInt)
            {
                name = name,
                filterMode = FilterMode.Trilinear,
                useMipMap = true,
                autoGenerateMips = true,
                // Os papéis da parede são vistos quase de lado (HTML: ai, anisotropy = 4).
                anisoLevel = 4,
            };
            Texture.Create();
            _settings.targetTexture = Texture;
            document.panelSettings = _settings;
            LegibilityDocuments.Register(document);
            if (sheet == null) return;
            var block = new MaterialPropertyBlock();
            sheet.GetPropertyBlock(block);
            block.SetTexture("_BaseMap", Texture);
            sheet.SetPropertyBlock(block);
        }

        public RenderTexture Texture { get; }

        public void Release()
        {
            LegibilityDocuments.Unregister(_document);
            _settings.targetTexture = null;
            Texture.Release();
            Object.Destroy(Texture);
            Object.Destroy(_settings);
        }
    }
}
