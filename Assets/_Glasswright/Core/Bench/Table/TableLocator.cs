using System.Linq;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · o localizador (F10, loja L03; HTML: C7.loc, localizar, _desenharLocalizador): cada toque na mesma peça
    /// aperta a região do lugar dela, do quadrante do tabuleiro ao nono e, no terceiro, ao contorno do alvo; outra peça
    /// recomeça do quadrante. O desenho pulsa com o tempo desde o último toque, e o encaixe da peça o apaga
    /// (<see cref="BenchTable.TrySnap"/>).
    /// </summary>
    public sealed class TableLocator
    {
        /// <summary>O preenchimento da região (HTML: rgba(47,79,168,…)).</summary>
        public static readonly int3 FillRgb = new int3(47, 79, 168);

        /// <summary>O traço da região e do contorno (HTML: rgba(111,143,224,…)).</summary>
        public static readonly int3 StrokeRgb = new int3(111, 143, 224);

        /// <summary>A largura do traço da região, em px do canvas (HTML: lineWidth 3).</summary>
        public const double RegionWidth = 3;

        /// <summary>A margem da região dentro da célula e o raio dos cantos (HTML: roundRect(x + 6, …, 14)).</summary>
        public const double RegionInset = 6, RegionRadius = 14;

        /// <summary>
        /// As três passadas do contorno brilhante: a largura (vezes a base) e o alfa (vezes o do pulso) de cada uma
        /// (HTML: d6, [[4,2, ,1], [2,6, ,22], [1, 1]]).
        /// </summary>
        public static readonly double2[] GlowLayers = { new double2(4.2, .1), new double2(2.6, .22), new double2(1, 1) };

        /// <summary>A peça localizada, ou null (HTML: loc.peca).</summary>
        public TablePiece Piece { get; private set; }

        /// <summary>0 sem peça; 1 o quadrante, 2 o nono, 3 o contorno do alvo (HTML: loc.passo).</summary>
        public int Step { get; private set; }

        /// <summary>O tempo desde o último toque, em segundos (HTML: loc.t).</summary>
        public double Time { get; private set; }

        /// <summary>
        /// Um toque do localizador nesta peça (HTML: localizar): a mesma peça passa ao passo seguinte, até 3; outra
        /// começa do 1. Peça nula ou já no lugar não muda nada.
        /// </summary>
        public void Locate(TablePiece piece)
        {
            if (piece == null || piece.Placed) return;
            Step = Piece == piece ? math.min(3, Step + 1) : 1;
            Piece = piece;
            Time = 0;
        }

        /// <summary>Apaga o localizador (HTML: loc = {peca: null, passo: 0, t: 0}).</summary>
        public void Clear()
        {
            Piece = null;
            Step = 0;
            Time = 0;
        }

        /// <summary>O tempo do pulso anda com a mesa (HTML: atualizar, loc.t += dt).</summary>
        public void Advance(double dt)
        {
            if (Piece != null) Time += dt;
        }

        /// <summary>O pulso de 0 a 1; com o movimento reduzido fica em ,6 (HTML: .5 + .5 · sin(t · 5)).</summary>
        public double Pulse(bool reducedMotion) => reducedMotion ? .6 : .5 + .5 * math.sin(Time * 5);

        /// <summary>
        /// A região dos passos 1 e 2 no mundo (x, y, largura, altura): a célula de 2 × 2 ou 3 × 3 do tabuleiro onde fica
        /// o alvo da peça, com 6 px de margem (HTML: _desenharLocalizador, J dividido em s × s).
        /// </summary>
        public double4 Region()
        {
            var board = TableLayout.Board;
            var n = Step == 1 ? 2 : 3;
            var w = board.z / n;
            var h = board.w / n;
            var c = math.clamp(math.floor((Piece.Target.x - board.x) / w), 0, n - 1);
            var l = math.clamp(math.floor((Piece.Target.y - board.y) / h), 0, n - 1);
            return new double4(board.x + c * w + RegionInset, board.y + l * h + RegionInset, w - 2 * RegionInset,
                h - 2 * RegionInset);
        }

        /// <summary>O alfa do preenchimento da região (HTML: .16 + .08 · pulso).</summary>
        public static double FillAlpha(double pulse) => .16 + .08 * pulse;

        /// <summary>O alfa do traço da região (HTML: .7 + .3 · pulso).</summary>
        public static double StrokeAlpha(double pulse) => .7 + .3 * pulse;

        /// <summary>O alfa do contorno do alvo no passo 3 (HTML: d6 com .6 + .4 · pulso).</summary>
        public static double GlowAlpha(double pulse) => .6 + .4 * pulse;

        /// <summary>A largura de base do contorno do alvo no passo 3 (HTML: d6 com 3 + 2 · pulso).</summary>
        public static double GlowWidth(double pulse) => 3 + 2 * pulse;

        /// <summary>O traço do brilho da última peça (HTML: rgba(160,186,255,…)).</summary>
        public static readonly int3 LastStrokeRgb = new int3(160, 186, 255);

        /// <summary>O brilho da última peça: o raio vezes este fator (HTML: arc(x, y, _raio · 1,15)).</summary>
        public const double LastRadiusFactor = 1.15;

        /// <summary>O raio do brilho quando a peça ainda não tem raio (HTML: _raio || 40).</summary>
        public const double LastRadiusFallback = 40;

        /// <summary>
        /// A única peça que falta, solta e fora da mão, para o brilho da última peça; null se faltar mais de uma ou se
        /// ela estiver na mão (HTML: pecas.filter(!enc), length === 1 e !arrastando).
        /// </summary>
        public static TablePiece LastPiece(BenchTable table)
        {
            TablePiece last = null;
            foreach (var p in table.Pieces)
            {
                if (p.Placed) continue;
                if (last != null) return null;
                last = p;
            }
            return last != null && !last.Held ? last : null;
        }

        /// <summary>
        /// O raio da peça em px da mesa (HTML: _visivel, _raio): o canto mais longe do centro da caixa alargada em
        /// 4 px da mesa, vezes a escala, mais 8.
        /// </summary>
        public static double Radius(BenchTable table, TablePiece piece)
        {
            var s = table.BoardScale;
            var pad = 4 / s;
            var b = piece.Shape.RawBounds;
            var c = piece.Shape.Center;
            double x = b.x - pad, y = b.y - pad, w = b.z + 2 * pad, h = b.w + 2 * pad;
            return math.sqrt(math.square(math.max(math.abs(x - c.x), math.abs(x + w - c.x))) +
                             math.square(math.max(math.abs(y - c.y), math.abs(y + h - c.y)))) * s + 8;
        }

        /// <summary>O pulso do brilho da última peça, pelo relógio do jogo; ,7 com o movimento reduzido.</summary>
        public static double LastPulse(double time, bool reducedMotion) =>
            reducedMotion ? .7 : .5 + .5 * math.sin(time * 5);

        /// <summary>O alfa do preenchimento do brilho da última peça (HTML: .1 + .14 · pulso).</summary>
        public static double LastFillAlpha(double pulse) => .1 + .14 * pulse;

        /// <summary>O alfa do traço do brilho da última peça (HTML: .45 + .4 · pulso).</summary>
        public static double LastStrokeAlpha(double pulse) => .45 + .4 * pulse;

        /// <summary>
        /// O contorno do alvo da peça no mundo (HTML: pathAlvo): os polígonos do vidro (fechados) ou as linhas da tira
        /// (abertas), postos no lugar da peça no tabuleiro.
        /// </summary>
        public static double2[][] TargetPath(BenchTable table, TablePiece piece)
        {
            var s = table.BoardScale;
            var c = piece.Shape.Center;
            return piece.Shape.Paths.Select(path => path.Select(p => piece.Target + (p - c) * s).ToArray()).ToArray();
        }
    }
}
