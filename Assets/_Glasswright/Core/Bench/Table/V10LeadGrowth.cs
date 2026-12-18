using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · o chumbo que se fecha em volta da peça que encaixa, no corte de chumbo dos desenhos da v10 (HTML:
    /// gw10_chumbo). Cada vidro encaixado começa a fechar no contato (ou logo, sem assentar) e leva ,42 s: um traço que
    /// corre o contorno do alvo (setLineDash com L·e de traço), mais largo no começo, e um brilho somado que apaga. As
    /// peças já encaixadas na primeira vez (a mesa que abre) e as que já fecharam ficam no chumbo fixo.
    /// </summary>
    public sealed class V10LeadGrowth
    {
        /// <summary>Segundos para o chumbo fechar (HTML: t − _g10 &lt; ,42).</summary>
        public const double Duration = .42;

        /// <summary>Quanto o traço começa mais largo (HTML: g·(1 + ,25·(1 − e))).</summary>
        public const double ExtraWidth = .25;

        /// <summary>Largura do brilho, em g (HTML: lineWidth = g·1,6).</summary>
        public const double GlowWidth = 1.6;

        /// <summary>Alfa do brilho no começo (HTML: globalAlpha = ,35·(1 − k)).</summary>
        public const double GlowAlphaStart = .35;

        /// <summary>A cor do brilho, #FFE9B8 (HTML: strokeStyle, lighter).</summary>
        public static readonly int3 GlowRgb = new int3(255, 233, 184);

        private readonly Dictionary<TablePiece, double> _times = new Dictionary<TablePiece, double>();
        private readonly List<TablePiece> _growing = new List<TablePiece>();
        private bool _started;

        /// <summary>As peças cujo chumbo ainda fecha, na ordem em que começaram.</summary>
        public IReadOnlyList<TablePiece> Growing => _growing;

        /// <summary>
        /// Avança <paramref name="dt"/> s e começa o chumbo dos vidros que chegaram ao alvo (encaixados, sem assentar
        /// ou já no contato). Na primeira chamada eles já entram fechados (HTML: ini, _g10 = t − 9). Devolve se algum
        /// chumbo começou, fecha ou acabou de fechar.
        /// </summary>
        public bool Advance(BenchTable table, double dt)
        {
            var first = !_started;
            _started = true;
            var changed = _growing.Count > 0;
            for (var i = _growing.Count - 1; i >= 0; i--)
            {
                var p = _growing[i];
                var t = _times[p] + dt;
                _times[p] = t;
                if (t >= Duration) _growing.RemoveAt(i);
            }
            foreach (var p in table.Pieces)
            {
                if (p.IsLead || !p.Placed || _times.ContainsKey(p)) continue;
                if (p.Settle.HasValue && !p.SettleContact) continue;
                // HTML: _g10 nunca é apagado: a peça que volta ao alvo depois de desfeita já está fechada.
                _times[p] = first ? Duration : 0;
                if (!first)
                {
                    _growing.Add(p);
                    changed = true;
                }
            }
            return changed;
        }

        /// <summary>Se o chumbo da peça já fechou (entra no chumbo fixo).</summary>
        public bool Grown(TablePiece piece) => _times.TryGetValue(piece, out var t) && t >= Duration;

        /// <summary>O avanço k de 0 a 1 do chumbo da peça (HTML: min(1, (t − _g10) / ,42)).</summary>
        public double Progress(TablePiece piece) =>
            _times.TryGetValue(piece, out var t) ? math.min(1, t / Duration) : 0;

        /// <summary>O avanço suavizado e = 1 − (1 − k)³.</summary>
        public static double Ease(double k) => 1 - math.pow(1 - k, 3);

        /// <summary>O fator da largura g do traço (HTML: 1 + ,25·(1 − e)).</summary>
        public static double WidthFactor(double k) => 1 + ExtraWidth * (1 - Ease(k));

        /// <summary>O alfa do brilho (HTML: ,35·(1 − k)).</summary>
        public static double GlowAlpha(double k) => GlowAlphaStart * (1 - k);

        /// <summary>O comprimento do traço no contorno de perímetro <paramref name="perimeter"/> (HTML: max(1, L·e)).</summary>
        public static double DashLength(double k, double perimeter) => math.max(1, perimeter * Ease(k));

        /// <summary>O perímetro dos contornos fechados (HTML: gw10_perim, a soma de todos os polígonos).</summary>
        public static double Perimeter(IReadOnlyList<double2[]> paths)
        {
            var l = 0.0;
            foreach (var path in paths)
                for (var i = 0; i < path.Length; i++)
                    l += math.distance(path[i], path[(i + 1) % path.Length]);
            return l;
        }

        /// <summary>
        /// O começo de cada contorno fechado até <paramref name="length"/> (HTML: setLineDash([L·e, L + 4]); o tracejado
        /// recomeça em cada subcaminho, e o vão L + 4 é maior que qualquer um), como linhas abertas. O contorno inteiro
        /// volta fechado no ponto de partida.
        /// </summary>
        public static List<double2[]> Partial(IReadOnlyList<double2[]> paths, double length)
        {
            var lines = new List<double2[]>();
            foreach (var path in paths)
            {
                if (path.Length < 2) continue;
                var line = new List<double2> { path[0] };
                var left = length;
                for (var i = 0; i < path.Length && left > 0; i++)
                {
                    var a = path[i];
                    var b = path[(i + 1) % path.Length];
                    var d = math.distance(a, b);
                    if (d >= left)
                    {
                        line.Add(d > 0 ? a + (b - a) * (left / d) : b);
                        left = 0;
                    }
                    else
                    {
                        line.Add(b);
                        left -= d;
                    }
                }
                lines.Add(line.ToArray());
            }
            return lines;
        }
    }
}
