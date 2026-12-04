using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · grupos de peças para desenhar o verso (HTML: f9) de várias de uma vez. O HTML desfoca o sprite de cada
    /// peça sozinho; aqui cada grupo é desfocado numa passada só, então as peças de um grupo ficam longe o bastante
    /// para o desfoque de uma não alcançar a outra, e todas têm o mesmo raio de desfoque.
    /// </summary>
    public static class PieceBackBatches
    {
        /// <summary>Os grupos, na ordem das peças: cada peça entra no primeiro grupo em que cabe.</summary>
        public static List<Batch> Build(StainedGlass glass, IReadOnlyList<CutPiece> pieces, double quality)
        {
            var batches = new List<Batch>();
            for (var i = 0; i < pieces.Count; i++)
            {
                var area = Area.For(PieceSpriteLayout.For(glass, pieces[i], quality));
                Batch target = null;
                foreach (var b in batches)
                {
                    if (b.Blur != area.Blur) continue;
                    var free = true;
                    foreach (var other in b.Areas)
                        if (other.Overlaps(area))
                        {
                            free = false;
                            break;
                        }
                    if (!free) continue;
                    target = b;
                    break;
                }
                if (target == null) batches.Add(target = new Batch(area.Blur));
                target.Add(i, area);
            }
            return batches;
        }

        /// <summary>Um grupo: as peças (índices), o que cada uma alcança e o raio de desfoque de todas.</summary>
        public sealed class Batch
        {
            private readonly List<int> _pieces = new List<int>();
            private readonly List<Area> _areas = new List<Area>();

            internal Batch(int blur) => Blur = blur;

            public int Blur { get; }

            public IReadOnlyList<int> Pieces => _pieces;

            public IReadOnlyList<Area> Areas => _areas;

            internal void Add(int piece, Area area)
            {
                _pieces.Add(piece);
                _areas.Add(area);
            }
        }

        /// <summary>
        /// O retângulo, em px da arte, que o desfoque de uma peça lê e escreve: a caixa do sprite com o alcance da
        /// gaussiana (3 desvios) e mais 1 px de cada lado.
        /// </summary>
        public readonly struct Area
        {
            private Area(double2 min, double2 max, int blur)
            {
                Min = min;
                Max = max;
                Blur = blur;
            }

            public double2 Min { get; }

            public double2 Max { get; }

            public int Blur { get; }

            internal static Area For(PieceSpriteLayout l)
            {
                var reach = 3 * l.BackBlur + 1;
                var min = new double2(l.X, l.Y) * l.K - reach;
                var max = new double2(l.X + l.Width, l.Y + l.Height) * l.K + reach;
                return new Area(min, max, l.BackBlur);
            }

            public bool Overlaps(Area o) =>
                Min.x < o.Max.x && o.Min.x < Max.x && Min.y < o.Max.y && o.Min.y < Max.y;
        }
    }
}
