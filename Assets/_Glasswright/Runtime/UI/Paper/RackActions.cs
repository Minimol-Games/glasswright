using System;

namespace Glasswright.UI.Paper
{
    /// <summary>E03 · o que o App faz com os toques no registro da estante.</summary>
    public sealed class RackActions
    {
        /// <summary>Escolhe a família.</summary>
        public Action<string> Select;

        /// <summary>Anda na lista (−1 ou +1).</summary>
        public Action<int> Move;

        /// <summary>Vai à Glass Co.</summary>
        public Action Shop;

        /// <summary>Mostra a pasta da galeria.</summary>
        public Action Gallery;

        public Action Leave;
    }
}
