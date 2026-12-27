using Glasswright.Core.Characters;
using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Glasswright.Bench.Rendering
{
    /// <summary>
    /// F01, C12 · lê a arte de um vitral reduzida, para achar a cor da luz dele (HTML: GWBinst.cor, drawImage 24×32) e a
    /// do selo do cliente (HTML: NV.selo, 8×8).
    /// </summary>
    public static class WindowArtSampler
    {
        // O drawImage do HTML lê pontos da arte inteira, sem a média dos mips, que mistura o chumbo e escurece a cor.
        private const float FullSizeOnly = -12;

        /// <summary>
        /// A cor da luz do vitral, ou null se ele quase não tem cor. Lê da placa de vídeo na hora: só para momentos
        /// parados, uma vez.
        /// </summary>
        public static Color? LightOf(Texture art)
        {
            var read = Read(art, WindowLight.SampleWidth, WindowLight.SampleHeight);
            var pixels = new int3[read.Length];
            for (var i = 0; i < read.Length; i++) pixels[i] = new int3(read[i].r, read[i].g, read[i].b);
            return WindowLight.Dominant(pixels) is { } c ? new Color32((byte)c.x, (byte)c.y, (byte)c.z, 255) : (Color?)null;
        }

        /// <summary>A cor do selo do cliente. Lê da placa de vídeo na hora: guardar o resultado.</summary>
        public static Color SealOf(Texture art)
        {
            const int n = WindowSeal.SampleSize;
            var read = Read(art, n, n);
            var pixels = new int4[read.Length];
            // A leitura começa na linha de baixo; o getImageData, na de cima.
            for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
            {
                var p = read[(n - 1 - y) * n + x];
                pixels[y * n + x] = new int4(p.r, p.g, p.b, p.a);
            }
            var c = WindowSeal.Colour(pixels);
            return new Color32((byte)c.x, (byte)c.y, (byte)c.z, 255);
        }

        // Os bytes sRGB da arte reduzida. O alvo acompanha a arte: numa textura sRGB a leitura vem em linear.
        private static Color32[] Read(Texture art, int w, int h)
        {
            var format = GraphicsFormatUtility.IsSRGBFormat(art.graphicsFormat) ? GraphicsFormat.R8G8B8A8_SRGB : GraphicsFormat.R8G8B8A8_UNorm;
            var small = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, format, 0));
            var copy = new Texture2D(w, h, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.None);
            var before = RenderTexture.active;
            var bias = art.mipMapBias;
            try
            {
                art.mipMapBias = FullSizeOnly;
                Graphics.Blit(art, small);
                RenderTexture.active = small;
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                return copy.GetPixels32();
            }
            finally
            {
                art.mipMapBias = bias;
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(small);
                Object.Destroy(copy);
            }
        }
    }
}
