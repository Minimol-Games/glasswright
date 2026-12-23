using Glasswright.Core.Windows;

namespace Glasswright.Core.House
{
    /// <summary>O que a legenda de perto do desenho da encomenda diz (HTML: ge.st vidi, caption).</summary>
    public readonly struct DrawingCaption
    {
        public DrawingCaption(string orderId, bool notMeasured, WindowSize size, bool byLetter)
        {
            OrderId = orderId;
            NotMeasured = notMeasured;
            Size = size;
            ByLetter = byLetter;
        }

        /// <summary>A encomenda em produção (de.cur); null deixa a prancheta vazia.</summary>
        public string OrderId { get; }

        /// <summary>Presencial e ainda sem medida: falta medir o vão na casa do cliente (NV.semMedida).</summary>
        public bool NotMeasured { get; }

        /// <summary>A medida do vão (NV.dimTxt); só vale com a medida tirada.</summary>
        public WindowSize Size { get; }

        /// <summary>Encomenda por carta: a medida veio do cliente (de.kind "carta").</summary>
        public bool ByLetter { get; }
    }
}
