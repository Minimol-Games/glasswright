namespace Glasswright.Core.State
{
    /// <summary>D04 · uma peça da mesa guardada (HTML: serializar, pecas[i]).</summary>
    public sealed class SavedPiece
    {
        /// <summary>Onde a peça está ou para onde ela vai, arredondado a 0,1 px (HTML: x, y).</summary>
        public double X { get; set; }
        public double Y { get; set; }

        /// <summary>Quartos de volta (HTML: g).</summary>
        public int Rotation { get; set; }

        /// <summary>Virada (HTML: v).</summary>
        public bool Back { get; set; }

        /// <summary>No lugar (HTML: e).</summary>
        public bool Placed { get; set; }

        /// <summary>Veio pronta do restauro parcial (HTML: f).</summary>
        public bool Fixed { get; set; }

        /// <summary>A ordem na pilha da mesa (HTML: z).</summary>
        public int Z { get; set; }

        /// <summary>O bloco da peça solta, ou null (HTML: gr).</summary>
        public int? Cluster { get; set; }

        /// <summary>O id do monte em que ela está guardada, ou null (HTML: b).</summary>
        public string Pile { get; set; }

        /// <summary>A peça chegou suja (HTML: s presente).</summary>
        public bool HasDirt { get; set; }

        /// <summary>O texto da máscara de sujeira; null na peça já limpa (HTML: s, 0 na limpa).</summary>
        public string Dirt { get; set; }
    }
}
