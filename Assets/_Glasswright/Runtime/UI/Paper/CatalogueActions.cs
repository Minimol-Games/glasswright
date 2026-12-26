using System;
using Glasswright.Core.House;

namespace Glasswright.UI.Paper
{
    /// <summary>O que cada toque do catálogo de discos pede ao App (E04; HTML: SCR.discos key e act).</summary>
    public sealed class CatalogueActions
    {
        public Action<CatalogueKey> Press;

        public Action<string> Select;

        public Action<int> Page;

        public Action<string> Play;

        /// <summary>Anota o disco escolhido, ou o risca do cupom.</summary>
        public Action Note;

        public Action<string> CrossOut;

        public Action Post;

        public Action KeepReceipt;

        public Action Leave;

        /// <summary>"Mostrar a pasta": a galeria de Bath, na oficina.</summary>
        public Action Gallery;
    }
}
