using System;
using UnityEngine.Localization;

namespace Glasswright.Framework.Reading
{
    /// <summary>Um texto aberto no avanço de leitura (o objeto passado a GWLE.abre).</summary>
    public sealed class ReadingText
    {
        public ReadingKind Kind { get; set; } = ReadingKind.Dialogue;

        /// <summary>Modal engole o clique; legenda não (HTML: modal = true por padrão).</summary>
        public bool Modal { get; set; } = true;

        /// <summary>Último texto da sequência: a dica diz "fechar" (a.ultima).</summary>
        public bool Last { get; set; }

        /// <summary>O texto, na língua atual; a apresentação acompanha a troca de língua.</summary>
        public LocalizedString Body { get; set; }

        /// <summary>A fala sai no balão de um personagem, e não na legenda (F03).</summary>
        public bool InBalloon { get; set; }

        /// <summary>Digitação em curso, se houver (a.cur).</summary>
        public ITypewriter Typewriter { get; set; }

        /// <summary>Chamado quando o jogador avança (a.fim).</summary>
        public Action OnAdvance { get; set; }
    }
}
