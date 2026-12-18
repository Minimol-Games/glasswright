using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · o desfazer da mesa (HTML: lembrar, esquecer, podeDesfazer e desfazer): antes de mexer em várias peças ou nos
    /// montes, a mesa guarda um passo com o nome da ação, onde cada peça estava (o fim do movimento em curso), o monte, a
    /// ordem e o bloco dela, uma cópia dos montes e o zoom de casa; guarda até 10. Desfazer volta o último: os montes, e
    /// as peças que não foram encaixadas voltam ao monte ou deslizam ,3 s até onde estavam; peça num monte que deixou de
    /// existir volta à mesa; com outro zoom de casa, a câmera centraliza.
    /// </summary>
    public sealed class TableHistory
    {
        /// <summary>Quantos passos ficam guardados (HTML: pilha.length &gt; 10 → shift).</summary>
        public const int MaxSteps = 10;

        /// <summary>Quanto a peça leva para voltar ao lugar (HTML: mover(s, r.x, r.y, ,3)).</summary>
        public const double SlideBack = .3;

        // Os nomes dos passos, os do HTML (são as chaves das mensagens do desfazer).
        public const string Spread = "espalhar", Gather = "juntar", Group = "selecao", Suggest = "sugerir",
            Store = "guardar", Take = "tirar", NewPile = "novoMonte", Return = "devolver", ReturnAll = "devolverTodas",
            SpreadHere = "espalharAqui", GatherHere = "juntarAqui", DeletePile = "apagarMonte", Merge = "fundir",
            Mat = "tapete", MoveMat = "moverTapete", TidyMat = "arrumarTapete", GatherMat = "recolherTapete",
            StoreMat = "guardarTapete", RemoveMat = "tirarTapete", Cluster = "bloco", BreakCluster = "soltarBloco";

        private readonly BenchTable _table;
        private readonly List<Step> _steps = new List<Step>();

        internal TableHistory(BenchTable table) => _table = table;

        /// <summary>Há o que desfazer (HTML: podeDesfazer).</summary>
        public bool CanUndo => _steps.Count > 0;

        /// <summary>O nome do último passo guardado, ou null.</summary>
        public string Last => _steps.Count > 0 ? _steps[_steps.Count - 1].Name : null;

        /// <summary>Guarda um passo com estas peças, antes de mexer nelas (HTML: lembrar).</summary>
        public void Remember(IEnumerable<TablePiece> pieces, string name)
        {
            var memo = pieces.Select(p => new PieceMemo(p, p.Move is { } m ? m.To : p.Position, p.Pile?.Id, p.Z,
                p.Cluster)).ToList();
            var (piles, created) = _table.Piles.Save();
            _steps.Add(new Step(name, _table.HomeZoom, piles, created, memo));
            if (_steps.Count > MaxSteps) _steps.RemoveAt(0);
        }

        /// <summary>Tira o último passo se ele tem este nome: a ação não aconteceu (HTML: esquecer).</summary>
        public void Forget(string name)
        {
            if (Last == name) _steps.RemoveAt(_steps.Count - 1);
        }

        /// <summary>Esquece tudo (outra mesa).</summary>
        public void Clear() => _steps.Clear();

        /// <summary>
        /// Volta o último passo (HTML: desfazer) e devolve o nome dele, ou null sem passo. As peças que voltaram ficam em
        /// <paramref name="touched"/>, para saírem da seleção.
        /// </summary>
        public string Undo(TableCamera camera, List<TablePiece> touched = null)
        {
            if (_steps.Count == 0) return null;
            var s = _steps[_steps.Count - 1];
            _steps.RemoveAt(_steps.Count - 1);
            var piles = _table.Piles;
            piles.Restore(s.Piles, s.Created);
            var byId = piles.All.ToDictionary(p => p.Id);
            var restored = new HashSet<TablePiece>();
            foreach (var m in s.Pieces)
            {
                var p = m.Piece;
                restored.Add(p);
                if (p.Placed) continue;
                var pile = m.PileId != null && byId.TryGetValue(m.PileId, out var q) ? q : null;
                var entering = p.Pile == null && pile != null;
                p.Pile = pile;
                p.Z = m.Z;
                p.Cluster = pile != null ? null : m.Cluster;
                touched?.Add(p);
                if (pile == null) _table.Slide(p, m.Position, SlideBack);
                else if (entering) p.Move = null;
            }

            // As outras peças guardadas passam para as cópias dos montes; as de um monte que não existe mais voltam.
            var orphans = new List<TablePiece>();
            foreach (var p in _table.Pieces)
            {
                if (p.Pile == null || restored.Contains(p)) continue;
                if (byId.TryGetValue(p.Pile.Id, out var q)) p.Pile = q;
                else if (!p.Placed) orphans.Add(p);
                else p.Pile = null;
            }
            if (orphans.Count > 0) piles.ReturnPieces(orphans, camera, false); // HTML: devolverPecas(t, false)

            if (s.HomeZoom != _table.HomeZoom)
            {
                _table.HomeZoom = s.HomeZoom;
                camera.HomeZoom = s.HomeZoom;
                camera.Center(false);
            }
            return s.Name;
        }

        private sealed class Step
        {
            public Step(string name, double homeZoom, List<TablePile> piles, int created, List<PieceMemo> pieces)
            {
                Name = name;
                HomeZoom = homeZoom;
                Piles = piles;
                Created = created;
                Pieces = pieces;
            }

            public string Name { get; }
            public double HomeZoom { get; }
            public List<TablePile> Piles { get; }
            public int Created { get; }
            public List<PieceMemo> Pieces { get; }
        }

        private readonly struct PieceMemo
        {
            public PieceMemo(TablePiece piece, double2 position, string pileId, int z, int? cluster)
            {
                Piece = piece;
                Position = position;
                PileId = pileId;
                Z = z;
                Cluster = cluster;
            }

            public TablePiece Piece { get; }
            public double2 Position { get; }
            public string PileId { get; }
            public int Z { get; }
            public int? Cluster { get; }
        }
    }
}
