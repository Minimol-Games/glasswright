using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · a base do nome de um monte (HTML: monte.base): o número do "Monte N", ou cantos, bordas, chumbo ou a cor
    /// que as peças guardadas têm em comum. O texto sai da UI, na língua do jogo (HTML: lr).
    /// </summary>
    public readonly struct PileBase : IEquatable<PileBase>
    {
        // HTML: er, a cor dá nome ao monte quando ao menos 75% das peças a têm.
        private const double ColorShare = .75;

        public PileBase(PileBaseKind kind, int number = 0, string color = null)
        {
            Kind = kind;
            Number = number;
            Color = color;
        }

        public PileBaseKind Kind { get; }

        /// <summary>O N do "Monte N" (HTML: base.n).</summary>
        public int Number { get; }

        /// <summary>O nome da cor, em PT como no HTML: vermelho, laranja, amarelo… (HTML: base.cor, $t).</summary>
        public string Color { get; }

        public static PileBase Numbered(int n) => new PileBase(PileBaseKind.Number, n);

        /// <summary>
        /// O nome que um monte novo ganha pelas peças (HTML: er): todas cantos, todas bordas de vidro, todas chumbo, a
        /// cor de ao menos 75% (com 2 peças ou mais), ou "Monte <paramref name="number"/>".
        /// </summary>
        public static PileBase For(BenchTable table, IReadOnlyList<TablePiece> pieces, int number)
        {
            if (pieces.Count > 0 && All(pieces, table.IsCorner)) return new PileBase(PileBaseKind.Corner);
            if (pieces.Count > 0 && All(pieces, p => !p.IsLead && p.Shape.Border)) return new PileBase(PileBaseKind.Border);
            if (pieces.Count > 0 && All(pieces, p => p.IsLead)) return new PileBase(PileBaseKind.Lead);
            if (pieces.Count >= 2)
            {
                // HTML: um Map na ordem em que as cores aparecem, e o sort estável pela contagem.
                var names = new List<string>();
                var counts = new Dictionary<string, int>();
                foreach (var p in pieces)
                {
                    if (p.IsLead || p.Shape.Color == null) continue;
                    var n = ColorName(p.Shape.Color);
                    if (!counts.ContainsKey(n))
                    {
                        counts[n] = 0;
                        names.Add(n);
                    }
                    counts[n]++;
                }

                string top = null;
                foreach (var n in names)
                    if (top == null || counts[n] > counts[top])
                        top = n;
                if (top != null && counts[top] >= pieces.Count * ColorShare) return new PileBase(PileBaseKind.Color, 0, top);
            }

            return Numbered(number);
        }

        /// <summary>
        /// O nome da cor de um hex pelo matiz, saturação e luz (HTML: $t com kc): branco, preto, cinza, vermelho,
        /// marrom, laranja, amarelo, verde, turquesa, azul, roxo ou rosa.
        /// </summary>
        public static string ColorName(string hex)
        {
            var (h, s, l) = Hsl(hex);
            if (s < .16 || l > .9) return l > .82 ? "branco" : l < .2 ? "preto" : "cinza";
            if (l < .13) return "preto";
            if (h < 14 || h >= 340) return "vermelho";
            if (h < 40) return l < .42 ? "marrom" : "laranja";
            if (h < 68) return l < .36 ? "marrom" : "amarelo";
            if (h < 165) return "verde";
            if (h < 200) return "turquesa";
            if (h < 252) return "azul";
            return h < 290 ? "roxo" : "rosa";
        }

        // HTML: kc, o HSL do hex.
        private static (double h, double s, double l) Hsl(string hex)
        {
            var v = int.Parse(hex.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            double a = (v >> 16 & 255) / 255.0, o = (v >> 8 & 255) / 255.0, t = (v & 255) / 255.0;
            double r = math.max(a, math.max(o, t)), s = math.min(a, math.min(o, t));
            double i = (r + s) / 2, n = r - s;
            var c = n == 0 ? 0 : i <= .5 ? n / (r + s) : n / (2 - r - s);
            double l = 0;
            if (n != 0)
            {
                l = r == a ? (o - t) / n % 6 : r == o ? (t - a) / n + 2 : (a - o) / n + 4;
                l *= 60;
                if (l < 0) l += 360;
            }
            return (l, c, i);
        }

        private static bool All(IReadOnlyList<TablePiece> pieces, Func<TablePiece, bool> test)
        {
            foreach (var p in pieces)
                if (!test(p))
                    return false;
            return true;
        }

        public bool Equals(PileBase other) => Kind == other.Kind && Number == other.Number && Color == other.Color;

        public override bool Equals(object obj) => obj is PileBase other && Equals(other);

        public override string ToString() => Kind == PileBaseKind.Number ? $"Number {Number}" :
            Kind == PileBaseKind.Color ? $"Color {Color}" : Kind.ToString();

        public override int GetHashCode() => ((int)Kind * 397 ^ Number) * 397 ^ (Color?.GetHashCode() ?? 0);
    }
}
