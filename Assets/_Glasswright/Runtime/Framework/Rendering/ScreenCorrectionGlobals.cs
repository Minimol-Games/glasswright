using Glasswright.Core.Options;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Framework.Rendering
{
    /// <summary>H · os valores da correção de cor e do brilho que os shaders da tela e dos painéis leem.</summary>
    public static class ScreenCorrectionGlobals
    {
        private static readonly int Red = Shader.PropertyToID("_GwCorrectionR");
        private static readonly int Green = Shader.PropertyToID("_GwCorrectionG");
        private static readonly int Blue = Shader.PropertyToID("_GwCorrectionB");
        private static readonly int Image = Shader.PropertyToID("_GwImageBrightness");
        private static readonly int Panel = Shader.PropertyToID("_GwPanelBrightness");
        private static readonly int On = Shader.PropertyToID("_GwCorrectionOn");

        /// <summary>A imagem da câmera passa pela correção.</summary>
        public static bool CorrectsImage => Shader.GetGlobalFloat(On) > 0;

        /// <param name="correction">A correção das opções.</param>
        /// <param name="panelBrightness">O brilho dos painéis, que na casa ficam de fora dele.</param>
        public static void Set(ScreenCorrection correction, double panelBrightness)
        {
            var rows = math.transpose(correction.Matrix);
            Shader.SetGlobalVector(Red, Row(rows.c0));
            Shader.SetGlobalVector(Green, Row(rows.c1));
            Shader.SetGlobalVector(Blue, Row(rows.c2));
            Shader.SetGlobalFloat(Image, (float)correction.Brightness);
            Shader.SetGlobalFloat(Panel, (float)panelBrightness);
            Shader.SetGlobalFloat(On, correction.Equals(ScreenCorrection.None) ? 0 : 1);
        }

        private static Vector4 Row(double3 r) => new Vector4((float)r.x, (float)r.y, (float)r.z, 0);
    }
}
