using System.Collections.Generic;
using Glasswright.Core.Bench.Table;

namespace Glasswright.Core.State
{
    /// <summary>
    /// D04 · a mesa da encomenda guardada no meio, para levantar e voltar ao mesmo ponto (HTML: b1 → f.enc(o).mesa =
    /// { fase, tempo, ajudas, ...v.serializar() }).
    /// </summary>
    public sealed class BenchTableSave
    {
        /// <summary>A etapa da mesa (HTML: fase).</summary>
        public BenchStage Stage { get; set; }

        /// <summary>O relógio da mesa, em segundos (HTML: tempo).</summary>
        public double Seconds { get; set; }

        /// <summary>As ajudas usadas, na ordem (HTML: ajudas).</summary>
        public List<string> Aids { get; } = new List<string>();

        /// <summary>O zoom de casa (HTML: zCasa).</summary>
        public double HomeZoom { get; set; }

        /// <summary>O zoom da mesa grande, ou null (HTML: ftqG.zl).</summary>
        public double? BigTableZoom { get; set; }

        /// <summary>A câmera: o zoom e o deslocamento de destino (HTML: cam).</summary>
        public double CameraZoom { get; set; }
        public double CameraX { get; set; }
        public double CameraY { get; set; }

        /// <summary>As peças estão no monte da separação manual (HTML: monte).</summary>
        public bool ManualPile { get; set; }

        /// <summary>A caixa de vidros já abriu (HTML: caixa).</summary>
        public bool GlassBoxOpen { get; set; }

        /// <summary>Quantos montes já nasceram, para o próximo id (HTML: nMonte).</summary>
        public int PilesCreated { get; set; }

        public List<SavedRect> Felts { get; } = new List<SavedRect>();
        public List<SavedPile> Piles { get; } = new List<SavedPile>();

        /// <summary>As peças, na ordem da mesa (HTML: pecas).</summary>
        public List<SavedPiece> Pieces { get; } = new List<SavedPiece>();
    }
}
