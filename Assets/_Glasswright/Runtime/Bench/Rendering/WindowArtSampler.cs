using Glasswright.Core.Characters;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace Glasswright.Bench.Rendering
{
    /// <summary>F01 · lê a arte de um vitral reduzida, para achar a cor da luz dele (HTML: GWBinst.cor, drawImage 24×32).</summary>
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
            const int w = WindowLight.SampleWidth, h = WindowLight.SampleHeight;
            var small = RenderTexture.GetTemporary(new RenderTextureDescriptor(w, h, GraphicsFormat.R8G8B8A8_UNorm, 0));
            var copy = new Texture2D(w, h, GraphicsFormat.R8G8B8A8_UNorm, TextureCreationFlags.None);
            var before = RenderTexture.active;
            var bias = art.mipMapBias;
            Color32[] read;
            try
            {
                art.mipMapBias = FullSizeOnly;
                Graphics.Blit(art, small);
                RenderTexture.active = small;
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                read = copy.GetPixels32();
            }
            finally
            {
                art.mipMapBias = bias;
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(small);
                Object.Destroy(copy);
            }
            var pixels = new int3[read.Length];
            for (var i = 0; i < read.Length; i++) pixels[i] = new int3(read[i].r, read[i].g, read[i].b);
            return WindowLight.Dominant(pixels) is { } c ? new Color32((byte)c.x, (byte)c.y, (byte)c.z, 255) : (Color?)null;
        }
    }
}
