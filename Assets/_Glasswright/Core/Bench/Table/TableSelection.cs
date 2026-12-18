using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · a seleção de peças da mesa (HTML: mesa.selecao, um Set na ordem em que as peças entram): Shift ou Ctrl +
    /// clique alterna a peça e o bloco dela, o retângulo e o laço pegam as soltas destravadas, o gatilho do gamepad pinta,
    /// pegar uma selecionada leva o grupo, e a barra da seleção espalha ou junta o grupo em volta do centro dele.
    /// </summary>
    public sealed class TableSelection
    {
        // HTML: juntarEm(D, L7(D), 40), o raio do "Juntar aqui".
        private const double GatherRadius = 40;

        private readonly BenchTable _table;
        private readonly List<TablePiece> _pieces = new List<TablePiece>();

        public TableSelection(BenchTable table) => _table = table;

        /// <summary>As peças selecionadas, na ordem em que entraram.</summary>
        public IReadOnlyList<TablePiece> Pieces => _pieces;

        public int Count => _pieces.Count;

        public bool Contains(TablePiece piece) => piece != null && _pieces.Contains(piece);

        /// <summary>O centro do grupo: a média das posições (HTML: L7).</summary>
        public double2 Center
        {
            get
            {
                var c = double2.zero;
                foreach (var p in _pieces) c += p.Position;
                return _pieces.Count > 0 ? c / _pieces.Count : c;
            }
        }

        /// <summary>Esvazia a seleção (HTML: selecao.clear()).</summary>
        public void Clear() => _pieces.Clear();

        /// <summary>D11 · tira estas peças da seleção (HTML: desfazer, selecao.delete).</summary>
        public void Remove(IEnumerable<TablePiece> pieces)
        {
            foreach (var p in pieces) _pieces.Remove(p);
        }

        /// <summary>
        /// Shift ou Ctrl + clique: tira a peça e o bloco dela se ela estava, senão põe (HTML: ftq_alternarSelecao).
        /// </summary>
        public void Toggle(TablePiece piece)
        {
            if (piece == null) return;
            var had = Contains(piece);
            foreach (var m in _table.Members(piece))
            {
                if (m.InCleaningTray) continue;
                if (had) _pieces.Remove(m);
                else if (!_pieces.Contains(m)) _pieces.Add(m);
            }
        }

        /// <summary>
        /// O gatilho do gamepad passa sobre a peça e ela entra (HTML: es, pintarSelecao). Devolve se entrou.
        /// </summary>
        public bool Paint(TablePiece piece)
        {
            if (piece == null || _pieces.Contains(piece)) return false;
            _pieces.Add(piece);
            return true;
        }

        /// <summary>
        /// Shift + arrastar: as soltas destravadas com o centro dentro do retângulo de tela entre
        /// <paramref name="screenA"/> e <paramref name="screenB"/> entram (HTML: A6 com G).
        /// </summary>
        public void SelectBox(double2 screenA, double2 screenB, TableCamera camera)
        {
            var a = camera.ScreenToWorld(math.min(screenA, screenB));
            var b = camera.ScreenToWorld(math.max(screenA, screenB));
            foreach (var p in _table.Loose)
                if (!_table.IsLocked(p) && p.Position.x >= a.x && p.Position.x <= b.x && p.Position.y >= a.y &&
                    p.Position.y <= b.y)
                    Paint(p);
        }

        /// <summary>
        /// Alt + arrastar: as soltas destravadas com o centro, na tela, dentro do laço entram; laço de menos de três
        /// pontos não pega nada (HTML: A6 com t2, o3).
        /// </summary>
        public void SelectLasso(IReadOnlyList<double2> screen, TableCamera camera)
        {
            if (screen == null || screen.Count <= 2) return;
            foreach (var p in _table.Loose)
            {
                if (_table.IsLocked(p)) continue;
                var s = camera.WorldToScreen(p.Position);
                if (Inside(s, screen)) Paint(p);
            }
        }

        /// <summary>
        /// Tira as que encaixaram, sumiram, foram para a bandeja ou para um monte, ou ficaram travadas pelo filtro (HTML: as, a cada
        /// quadro; tentarEncaixe e T também tiram).
        /// </summary>
        public void Prune() => _pieces.RemoveAll(p =>
            p.Placed || p.OffTable || p.InCleaningTray || _table.IsLocked(p));

        /// <summary>
        /// O que vai para a mão ao pegar <paramref name="piece"/>: o grupo todo se ela está selecionada com outras,
        /// senão só ela (e a seleção se esvazia, se ela não estava), sempre com o resto dos blocos; a pega vem primeiro
        /// (HTML: pointerdown, ftq_expandirBloco e Q7).
        /// </summary>
        public List<TablePiece> ToGrab(TablePiece piece)
        {
            var group = new List<TablePiece> { piece };
            if (Contains(piece) && _pieces.Count > 1)
                foreach (var p in _pieces)
                    if (p != piece)
                        group.Add(p);
            if (!Contains(piece)) _pieces.Clear();
            for (var i = 0; i < group.Count; i++)
                foreach (var m in _table.Members(group[i]))
                    if (!m.InCleaningTray && !group.Contains(m))
                        group.Add(m);
            return group;
        }

        /// <summary>"Espalhar aqui": o grupo em grade em volta do centro dele (HTML: espalharEm(D, L7(D))).</summary>
        public void SpreadHere()
        {
            if (_pieces.Count == 0) return;
            _table.History.Remember(_pieces, TableHistory.SpreadHere);
            _table.SpreadAt(_pieces, Center);
        }

        /// <summary>"Juntar aqui": o grupo num monte em volta do centro dele (HTML: juntarEm(D, L7(D), 40)).</summary>
        public void GatherHere()
        {
            if (_pieces.Count == 0) return;
            _table.History.Remember(_pieces, TableHistory.GatherHere);
            _table.GatherAt(_pieces, Center, GatherRadius);
        }

        // HTML: o3, o ponto dentro do polígono pela regra par-ímpar.
        private static bool Inside(double2 p, IReadOnlyList<double2> poly)
        {
            var inside = false;
            for (int r = 0, s = poly.Count - 1; r < poly.Count; s = r++)
            {
                double ix = poly[r].x, iy = poly[r].y, cx = poly[s].x, cy = poly[s].y;
                if (iy > p.y != cy > p.y && p.x < (cx - ix) * (p.y - iy) / (cy - iy) + ix) inside = !inside;
            }
            return inside;
        }
    }
}
