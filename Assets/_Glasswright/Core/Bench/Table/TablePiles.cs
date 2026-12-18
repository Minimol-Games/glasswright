using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · os montes do trilho (HTML: mesa.montes e os métodos novoMonte, guardarEm, tirarDaBandeja, devolver,
    /// devolverTodas, espalharMonte, apagarMonte, fundir, renomear, pintar e mover1). Uma peça guardada sai da mesa (não
    /// aparece, não se pega, não entra no espalhar) até voltar.
    /// </summary>
    public sealed partial class TablePiles
    {
        /// <summary>A paleta das amostras, na ordem em que os montes novos a usam (HTML: b5).</summary>
        public static readonly IReadOnlyList<string> Palette = new[]
        {
            "#C9A35A", "#B5654A", "#5E8A6A", "#4F6FA8", "#8A5E9E", "#C77F9A", "#6F9AA8", "#A8A096",
        };

        /// <summary>Os desenhos de amostra que um monte novo pode ganhar, 0 a 6 (HTML: criarMonte, Array(7)).</summary>
        public const int Patterns = 7;

        /// <summary>O nome dado pelo jogador cabe em 28 letras (HTML: renomear, slice(0, 28)).</summary>
        public const int NameLength = 28;

        // HTML: devolverPecas e espalharMonte, as peças partem do trilho, (1800, 540) da tela.
        private static readonly double2 RailScreen = new double2(1800, 540);

        // HTML: espalharMonte sem zona livre, o centro (1540, 540) da tela.
        private static readonly double2 SpreadFallbackScreen = new double2(1540, 540);

        private const uint ReturnSalt = 48271; // o HTML sorteia com Date.now; aqui a semente da mesa e a vez

        private readonly BenchTable _table;
        private readonly List<TablePile> _piles = new List<TablePile>();
        private int _created; // HTML: _nMonte
        private int _returns;

        internal TablePiles(BenchTable table) => _table = table;

        /// <summary>Os montes, na ordem do trilho.</summary>
        public IReadOnlyList<TablePile> All => _piles;

        /// <summary>Quantas peças estão guardadas em algum monte (HTML: pecasEmMontes).</summary>
        public int Stored => _table.Pieces.Count(p => p.Pile != null && !p.Placed);

        /// <summary>O monte com este id, ou null (HTML: monte).</summary>
        public TablePile Find(string id) => _piles.FirstOrDefault(p => p.Id == id);

        /// <summary>As peças guardadas no monte, na ordem da mesa (HTML: pecasDoMonte).</summary>
        public IReadOnlyList<TablePiece> PiecesIn(TablePile pile) =>
            _table.Pieces.Where(p => p.Pile == pile && !p.Placed).ToList();

        /// <summary>
        /// Um monte novo no fim do trilho com as peças (HTML: novoMonte → criarMonte): o nome pelas peças
        /// (<see cref="PileBase.For"/>, contando os "Monte N" que já existem), a cor seguinte da paleta e o desenho menos
        /// usado. Sem peças, nasce vazio.
        /// </summary>
        public TablePile Create(IReadOnlyList<TablePiece> pieces)
        {
            var n = _piles.Count(p => p.Base.Kind == PileBaseKind.Number) + 1;
            var @base = pieces.Count > 0 ? PileBase.For(_table, pieces, n) : PileBase.Numbered(n);
            _table.History.Remember(pieces, TableHistory.NewPile);
            var pile = NewPile(@base, null, false, null);
            foreach (var p in pieces) Store(p, pile);
            return pile;
        }

        // HTML: criarMonte, o id "m" + ++_nMonte; sem cor, a seguinte da paleta; sem desenho, o menos usado.
        private TablePile NewPile(PileBase @base, string swatch, bool auto, int? pattern)
        {
            _created++;
            if (pattern == null)
            {
                var used = new int[Patterns];
                foreach (var p in _piles)
                    if (p.Pattern >= 0 && p.Pattern < Patterns)
                        used[p.Pattern]++;
                pattern = System.Array.IndexOf(used, used.Min());
            }
            var pile = new TablePile("m" + _created, @base, swatch ?? Palette[(_created - 1) % Palette.Count],
                pattern.Value) { Auto = auto };
            _piles.Add(pile);
            return pile;
        }

        /// <summary>
        /// Guarda as peças marcadas das sugestões (HTML: aplicarSugestoes): as peças de blocos ficam de fora
        /// (ftq_semBlocos); cada grupo com peças vai para o monte automático com a mesma base, ou para um monte
        /// automático novo com a cor e o desenho do grupo; depois os automáticos vazios e sem tapete saem
        /// (_limparAutoVazios). Devolve quantas peças foram guardadas.
        /// </summary>
        public int ApplySuggestions(PileSuggestions suggestions)
        {
            var groups = suggestions.Groups.Where(g => g.Marked).Select(g => (g, suggestions.Assigned(g)))
                .Where(x => x.Item2.Count > 0)
                .Select(x => (x.g, pieces: x.Item2.Where(p => p.Cluster == null).ToList())).ToList();
            var count = groups.SelectMany(x => x.pieces).Distinct().Count();
            if (count == 0) return 0;
            _table.History.Remember(groups.SelectMany(x => x.pieces).Distinct().ToList(), TableHistory.Suggest);
            foreach (var (g, pieces) in groups)
            {
                if (pieces.Count == 0) continue;
                var pile = _piles.FirstOrDefault(p => p.Auto && p.Base.Equals(g.Base)) ??
                           NewPile(g.Base, g.Swatch, true, g.Pattern);
                foreach (var p in pieces) Store(p, pile);
            }
            RemoveEmptyAuto();
            return count;
        }

        /// <summary>
        /// "Arrumar a mesa": as sugestões só pela cor, com as marcas de sempre, aplicadas de uma vez (HTML: T2 → U2).
        /// Devolve quantas peças foram guardadas e em quantos montes.
        /// </summary>
        public (int pieces, int piles) Tidy()
        {
            var s = PileSuggestions.For(_table, true, false);
            var piles = s.Groups.Count(g => g.Marked && s.Assigned(g).Count > 0);
            return (ApplySuggestions(s), piles);
        }

        // HTML: _limparAutoVazios, fica o monte do jogador, o que tem tapete e o automático com peça guardada.
        private void RemoveEmptyAuto()
        {
            var used = new HashSet<TablePile>(_table.Pieces.Where(p => p.Pile != null && !p.Placed).Select(p => p.Pile));
            _piles.RemoveAll(p => p.Auto && p.Mat == null && !used.Contains(p));
        }

        /// <summary>
        /// Guarda as peças no monte (HTML: guardarEm); sem <paramref name="remember"/>, não guarda passo de desfazer
        /// (HTML: guardar direto, a peça tirada que volta ao mesmo monte).
        /// </summary>
        public void StoreIn(IReadOnlyList<TablePiece> pieces, TablePile pile, bool remember = true)
        {
            if (pieces.Count == 0 || !_piles.Contains(pile)) return;
            if (remember) _table.History.Remember(pieces, TableHistory.Store);
            foreach (var p in pieces) Store(p, pile);
        }

        /// <summary>
        /// Tira a peça do monte para a mão, em <paramref name="world"/>, por cima de todas (HTML: tirarDaBandeja).
        /// </summary>
        public void Take(TablePiece piece, double2 world)
        {
            piece.Pile = null;
            piece.Position = world;
            piece.Move = null;
            piece.Z = _table.NextZ();
        }

        /// <summary>
        /// Devolve as peças à mesa: saem do trilho e se arrumam na grade livre que a câmera vê (HTML: devolverPecas,
        /// _layout com as zonas da câmera).
        /// </summary>
        public void ReturnPieces(IReadOnlyList<TablePiece> pieces, TableCamera camera, bool fromRail = true)
        {
            if (pieces.Count == 0) return;
            var from = camera.ScreenToWorld(RailScreen);
            foreach (var p in pieces)
            {
                p.Pile = null;
                p.Held = false;
                if (fromRail) p.Position = from;
                p.Z = _table.NextZ();
            }
            _returns++;
            _table.LayoutInView(pieces.ToList(), camera, new CutRandom(_table.Setup.Seed ^ unchecked((uint)_returns * ReturnSalt)));
        }

        /// <summary>Devolve à mesa as peças do monte; o monte fica, vazio (HTML: devolver). Devolve quantas.</summary>
        public int Return(TablePile pile, TableCamera camera)
        {
            var pieces = PiecesIn(pile);
            if (pieces.Count == 0) return 0;
            _table.History.Remember(pieces, TableHistory.Return);
            ReturnPieces(pieces, camera);
            return pieces.Count;
        }

        /// <summary>Devolve à mesa as peças de todos os montes (HTML: devolverTodas). Devolve quantas.</summary>
        public int ReturnAll(TableCamera camera)
        {
            var pieces = _table.Pieces.Where(p => p.Pile != null && !p.Placed).ToList();
            if (pieces.Count == 0) return 0;
            _table.History.Remember(pieces, TableHistory.ReturnAll);
            ReturnPieces(pieces, camera);
            RemoveEmptyAuto();
            return pieces.Count;
        }

        /// <summary>
        /// "Espalhar aqui": as peças do monte saem do trilho e se espalham em grade no meio da maior faixa livre que a
        /// câmera vê (HTML: espalharMonte → espalharEm). Devolve quantas.
        /// </summary>
        public int Spread(TablePile pile, TableCamera camera)
        {
            var pieces = PiecesIn(pile);
            if (pieces.Count == 0) return 0;
            _table.History.Remember(pieces, TableHistory.SpreadHere);
            var zones = _table.CameraZones(camera);
            double2 center;
            if (zones.Count > 0)
            {
                var r = zones.OrderByDescending(z => z.Rect.z * z.Rect.w).First().Rect;
                center = new double2(r.x + r.z / 2, r.y + r.w / 2);
            }
            else center = camera.ScreenToWorld(SpreadFallbackScreen);

            var from = camera.ScreenToWorld(RailScreen);
            foreach (var p in pieces)
            {
                p.Pile = null;
                p.Position = from;
            }
            _table.SpreadAt(pieces, center);
            return pieces.Count;
        }

        /// <summary>
        /// Desfaz o monte: ele sai do trilho e as guardadas voltam à mesa; o tapete some e as peças dele ficam onde estão
        /// (HTML: apagarMonte). Devolve quantas voltaram.
        /// </summary>
        public int Delete(TablePile pile, TableCamera camera)
        {
            var pieces = PiecesIn(pile);
            _table.History.Remember(pieces, TableHistory.DeletePile);
            _piles.Remove(pile);
            pile.Mat = null;
            ReturnPieces(pieces, camera);
            return pieces.Count;
        }

        /// <summary>
        /// Arrastar um monte sobre outro: as peças de <paramref name="from"/>, as guardadas e as do tapete, passam para
        /// <paramref name="into"/> e <paramref name="from"/> sai do trilho (HTML: fundir). False se são o mesmo.
        /// </summary>
        public bool Merge(TablePile from, TablePile into)
        {
            if (from == into || !_piles.Contains(from) || !_piles.Contains(into)) return false;
            var pieces = PiecesIn(from).Concat(PiecesOnMat(from)).ToList();
            _table.History.Remember(pieces, TableHistory.Merge);
            foreach (var p in pieces) Store(p, into);
            _piles.Remove(from);
            return true;
        }

        /// <summary>
        /// Dá nome ao monte: sem espaços nas pontas, até 28 letras; vazio volta ao nome da base. O monte deixa de ser
        /// automático (HTML: renomear).
        /// </summary>
        public void Rename(TablePile pile, string name)
        {
            var n = (name ?? "").Trim();
            if (n.Length > NameLength) n = n.Substring(0, NameLength);
            pile.Name = n.Length > 0 ? n : null;
            pile.Auto = false;
        }

        /// <summary>
        /// D11 · uma cópia dos montes, com o tapete de cada um, e a contagem dos criados, para o desfazer (HTML: lembrar,
        /// montes.map com tapete copiado e _nMonte).
        /// </summary>
        internal (List<TablePile> piles, int created) Save() =>
            (_piles.Select(p => new TablePile(p.Id, p.Base, p.Swatch, p.Pattern)
            {
                Name = p.Name, Auto = p.Auto, Mat = p.Mat, HandleLabelWidth = p.HandleLabelWidth,
            }).ToList(), _created);

        /// <summary>D11 · volta aos montes guardados por <see cref="Save"/> (HTML: desfazer, montes e _nMonte).</summary>
        internal void Restore(List<TablePile> piles, int created)
        {
            _piles.Clear();
            _piles.AddRange(piles);
            _created = created;
        }

        /// <summary>Troca a cor da amostra (HTML: pintar).</summary>
        public void Paint(TablePile pile, string color) => pile.Swatch = color;

        /// <summary>Sobe (−1) ou desce (+1) o monte no trilho, sem passar das pontas (HTML: mover1).</summary>
        public void MoveBy(TablePile pile, int delta)
        {
            var t = _piles.IndexOf(pile);
            var r = t + delta;
            if (t < 0 || r < 0 || r >= _piles.Count) return;
            _piles.RemoveAt(t);
            _piles.Insert(r, pile);
        }

        // HTML: guardar, a peça sai do bloco e da mão e vai para o monte.
        private void Store(TablePiece piece, TablePile pile)
        {
            _table.LeaveCluster(piece);
            piece.Pile = pile;
            piece.Move = null;
            piece.Held = false;
        }
    }
}
