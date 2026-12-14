using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D10 · a mão-guia do montar (HTML: M7, ligada pelo j7): com a mesa parada por 5 s, uma mão leva o fantasma aceso
    /// de uma peça até o lugar dela, em laço de 3,4 s, até o jogador pegar uma peça. A peça é a primeira tira de
    /// chumbo na estrutura, a primeira do anel 0 no radial e, nos outros cortes, a peça de borda de vidro mais perto do
    /// lugar (senão a primeira solta). Mexer o ponteiro zera o tempo parado, mas a mão já acesa continua acesa, como no
    /// HTML.
    /// </summary>
    public sealed class TableGuideHand
    {
        /// <summary>Segundos parados até a mão aparecer (HTML: parado &gt;= 5).</summary>
        public const double Delay = 5;

        /// <summary>Duração do laço do desenho (HTML: t = (t + dt) % 3,4).</summary>
        public const double Loop = 3.4;

        /// <summary>A escala do desenho da mão (HTML: scale(1,15, 1,15)).</summary>
        public const double HandScale = 1.15;

        /// <summary>O deslocamento da mão em relação à peça: a ponta do dedo fica no centro (HTML: translate(i − 18, n − 8)).</summary>
        public static readonly double2 HandOffset = new double2(-18, -8);

        /// <summary>O preenchimento da mão (HTML: fillStyle rgba(255,248,236,.9)).</summary>
        public static readonly ArtColor HandFill = ArtColor.Rgba(255, 248, 236, .9);

        /// <summary>O contorno da mão (HTML: strokeStyle rgba(40,30,24,.55), lineWidth 2,2).</summary>
        public static readonly ArtColor HandStroke = ArtColor.Rgba(40, 30, 24, .55);

        public const double HandLineWidth = 2.2;

        /// <summary>A sombra do preenchimento da mão (HTML: shadowColor rgba(0,0,0,.35), shadowBlur 10, shadowOffsetY 4).</summary>
        public static readonly ArtColor HandShadow = ArtColor.Rgba(0, 0, 0, .35);

        public const double HandShadowBlur = 10;
        public const double HandShadowOffsetY = 4;

        /// <summary>
        /// A área da textura da mão (Art/Textures/Html/Bench/GuideHand.png, tirada do canvas por
        /// Tools/extract/extract-bench-guide-hand-art.mjs): x, y, largura e altura em px da mesa a partir da origem da mão
        /// (<see cref="GuideHandFrame.HandOrigin"/>), já com a escala 1,15, o contorno e a sombra.
        /// </summary>
        public static readonly double4 HandArt = new double4(-16, -16, 100, 112);

        /// <summary>
        /// O caminho da mão em px antes da escala (HTML: E7, Path2D com curvas cúbicas; a ponta do indicador em (21,5; 3,5)).
        /// </summary>
        public const string HandPath =
            "M21 62C13 54 8 45 8 37v-8c0-3.5 4.5-4.6 6.4-1.6L18 33V7c0-4.8 7-4.8 7 0v19h2v-6c0-4.6 7-4.6 7 0v7h2v-5c0-4.6 " +
            "7-4.6 7 0v7h2v-3.5c0-4.6 7-4.6 7 0V44c0 10-7 18-16 18z";

        /// <summary>O preenchimento do anel 1 no radial, com alfa ,22 vezes o esmaecer (HTML: rgba(255,214,120,.22·c)).</summary>
        public static readonly ArtColor RingColor = ArtColor.Rgba(255, 214, 120, .22);

        // HTML: o desenhar; ,5 da peça, ,78 da mão, o anel 1 entre 2 e 2,9 s, a peça sobe 6 px entre ,5 e 2 s.
        private const double GhostAlpha = .5, HandAlpha = .78, RingAlpha = .22, Lift = 6, ReducedCap = .9;

        private readonly BenchTable _table;

        public TableGuideHand(BenchTable table)
        {
            _table = table;
            Piece = Choose(table);
        }

        /// <summary>A peça que a mão leva ao lugar, ou null (HTML: peca).</summary>
        public TablePiece Piece { get; private set; }

        /// <summary>Segundos sem mexer o ponteiro (HTML: parado).</summary>
        public double Idle { get; private set; }

        /// <summary>A mão apareceu (HTML: ativa).</summary>
        public bool Active { get; private set; }

        /// <summary>O tempo no laço de 3,4 s (HTML: t).</summary>
        public double Time { get; private set; }

        /// <summary>O jogador pegou uma peça, ou a mesa acabou: a mão não volta (HTML: encerrada).</summary>
        public bool Ended { get; private set; }

        /// <summary>
        /// A mão só nasce na encomenda (não na mesa livre), com a opção <c>mesa.mao_guia</c> ligada e se o jogador ainda
        /// não pegou uma peça com ela neste corte (HTML: j7).
        /// </summary>
        public static bool Starts(bool freeTable, string option, bool seenForCut) =>
            !freeTable && option == "ligada" && !seenForCut;

        /// <summary>O jogador já pegou uma peça com a mão-guia neste corte (HTML: f.s.flags.maoGuia[corte]).</summary>
        public static bool Seen(GameState s, CutKind cut) => s.GuideHandCuts.Contains(cut.HtmlId());

        /// <summary>Marca o corte: a mão-guia não aparece mais nele (HTML: f.s.flags.maoGuia[r] = true no pegar).</summary>
        public static void MarkSeen(GameState s, CutKind cut) => s.GuideHandCuts.Add(cut.HtmlId());

        /// <summary>
        /// A peça da mão entre as soltas fora dos montes (HTML: _escolher): a primeira tira de chumbo na estrutura; a
        /// primeira do anel 0 (senão a primeira) no radial; nos outros, a de borda de vidro mais perto do lugar (ordem
        /// estável), senão a primeira.
        /// </summary>
        public static TablePiece Choose(BenchTable table)
        {
            var loose = table.Pieces.Where(p => !p.Placed && p.Pile == null).ToList();
            if (table.Kind == CutKind.Structure) return loose.FirstOrDefault(p => p.IsLead);
            if (table.Kind == CutKind.Radial) return loose.FirstOrDefault(p => p.Shape.Ring == 0) ?? loose.FirstOrDefault();
            return loose.Where(p => p.Shape.Border && !p.IsLead)
                       .OrderBy(p => SolderJoints.JsHypot(p.Position.x - p.Target.x, p.Position.y - p.Target.y))
                       .FirstOrDefault()
                   ?? loose.FirstOrDefault();
        }

        /// <summary>O ponteiro mexeu ou apertou (HTML: s2.parado = 0 no pointerdown e no pointermove).</summary>
        public void Moved() => Idle = 0;

        /// <summary>O jogador pegou uma peça, a mesa ficou completa ou a opção desligou (HTML: pegou).</summary>
        public void Grabbed()
        {
            Ended = true;
            Active = false;
        }

        /// <summary>
        /// O passo do montar (HTML: atualizar): troca a peça que encaixou, conta o tempo parado, acende aos 5 s e anda
        /// o laço.
        /// </summary>
        public void Advance(double dt)
        {
            if (Ended) return;
            if (Piece == null || Piece.Placed)
            {
                Piece = Choose(_table);
                if (Piece == null) return;
            }
            Idle += dt;
            if (!Active && Idle >= Delay)
            {
                Active = true;
                Time = 0;
            }
            if (Active) Time = (Time + dt) % Loop;
        }

        /// <summary>
        /// O desenho deste quadro (HTML: desenhar): a peça desliza do lugar onde está até o dela entre ,5 e 2 s
        /// (K2), erguida 6 px nesse trecho; aparece em ,5 s, fica até 2,4 s e some em ,5 s (no movimento reduzido, no
        /// máximo ,9); o anel 1 do radial acende entre 2 e 2,9 s.
        /// </summary>
        public GuideHandFrame Frame(bool reducedMotion)
        {
            if (!Active || Ended || Piece == null) return default;
            var r = Time;
            var s = GlassBox.Ease(math.clamp((r - .5) / 1.5, 0, 1));
            var o = Piece;
            var x = o.Position.x + (o.Target.x - o.Position.x) * s;
            var y = o.Position.y + (o.Target.y - o.Position.y) * s - (r > .5 && r < 2 ? Lift : 0);
            var c = r < .5 ? r / .5 : r < 2.4 ? 1 : 1 - math.clamp((r - 2.4) / .5, 0, 1);
            if (reducedMotion) c = math.min(c, ReducedCap);
            var ring = _table.Kind == CutKind.Radial && _table.RingCount > 1 && r > 2 && r < 2.9 ? RingAlpha * c : 0;
            return new GuideHandFrame(true, new double2(x, y), GhostAlpha * c,
                new double2(x, y) + HandOffset, HandAlpha * c, ring);
        }

        /// <summary>
        /// O fantasma da peça como um passo do desenho das soltas: a arte acesa, no centro do quadro, sem giro nem verso
        /// e na escala da mesa, com o alfa do quadro (HTML: translate(i, n), drawImage(cv.lit, (bb.x − cx)·s, …)).
        /// </summary>
        public static LooseDraw Ghost(GuideHandFrame frame, TablePiece piece, PieceSpriteLayout sprite, double2 center,
            double boardScale)
        {
            var box = new double4((sprite.X - center.x) * boardScale, (sprite.Y - center.y) * boardScale,
                sprite.Width * boardScale, sprite.Height * boardScale);
            return new LooseDraw(piece.IsLead ? LooseSprite.Lead : LooseSprite.Front, LooseArt.Lit, frame.GhostCenter, 0,
                false, box, frame.GhostAlpha, false);
        }
    }
}
