using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>E06 · uma prancha na estante e a ficha dela, com os textos prontos. Null esconde.</summary>
    public sealed class BoardShelfCard
    {
        /// <summary>A encomenda leva a fita vermelha; a da galeria, a verde.</summary>
        public bool Order;

        /// <summary>A vaga "Nova prancha".</summary>
        public bool New;

        public RenderTexture Picture;

        /// <summary>O quanto já foi montado, de 0 a 100, ou null.</summary>
        public int? Percent;

        /// <summary>O nome do cliente, "na mesa" ou o título da vaga.</summary>
        public string Name;

        /// <summary>A linha de baixo da vaga.</summary>
        public string Note;

        public string Heading;
        public string Title;
        public string Subtitle;
        public string Text;
        public string SmallText;

        /// <summary>Peças, Paga e Agora: o rótulo e o valor.</summary>
        public readonly List<KeyValuePair<string, string>> Facts = new List<KeyValuePair<string, string>>();

        public string MainButton;
        public string UndoButton;
    }
}
