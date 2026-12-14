using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · um quadro da mão-guia do montar (HTML: M7.desenhar): o fantasma aceso da peça, a mão e o anel 1 do radial,
    /// em px da mesa.
    /// </summary>
    public readonly struct GuideHandFrame
    {
        public GuideHandFrame(bool visible, double2 ghostCenter, double ghostAlpha, double2 handOrigin, double handAlpha,
            double ringAlpha)
        {
            Visible = visible;
            GhostCenter = ghostCenter;
            GhostAlpha = ghostAlpha;
            HandOrigin = handOrigin;
            HandAlpha = handAlpha;
            RingAlpha = ringAlpha;
        }

        /// <summary>Há algo a desenhar neste quadro.</summary>
        public bool Visible { get; }

        /// <summary>O centro do fantasma da peça (HTML: translate(i, n)).</summary>
        public double2 GhostCenter { get; }

        /// <summary>O alfa do fantasma (HTML: ,5 · c).</summary>
        public double GhostAlpha { get; }

        /// <summary>Onde a origem do caminho da mão fica, antes da escala (HTML: translate(i − 18, n − 8)).</summary>
        public double2 HandOrigin { get; }

        /// <summary>O alfa da mão, no preenchimento e no contorno (HTML: ,78 · c).</summary>
        public double HandAlpha { get; }

        /// <summary>O alfa do preenchimento do anel 1 no radial, ou 0 (HTML: ,22 · c).</summary>
        public double RingAlpha { get; }
    }
}
