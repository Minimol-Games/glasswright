using Glasswright.Core.House;

namespace Glasswright.UI.Paper
{
    /// <summary>E05 · uma ferramenta pendurada no painel, com os textos prontos.</summary>
    public sealed class ToolShelfItem
    {
        public string Id;

        /// <summary>A posição dela no <see cref="ToolShelf.All"/>: a figura.</summary>
        public int Index;

        public string Name;

        /// <summary>De onde veio, ou "pago".</summary>
        public string Source;

        public ToolShelfState State;
        public bool Selected;

        /// <summary>O carimbo da novidade, ou null.</summary>
        public string Stamp;

        /// <summary>A etiqueta de quem está a caminho, ou null.</summary>
        public string Tag;
    }
}
