using System.Collections.Generic;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D13 · os passos do desenho de uma peça solta parada (HTML: _desenharPeca, sem arrastar, sem filtro e sem a escala
    /// da mesa). De frente: a sombra deslocada (7, 12) com alfa ,95 e cinco camadas da espessura descendo 1,5 px
    /// (gwRelPeca), a peça com o relevo (Hc, cvSolta) e, com a mesa acesa, a faixa do brilho (gwBrilho). Virada: só o
    /// verso, espelhado, sem sombra nem relevo. Por cima, a
    /// sujeira e o brilho da peça recém-limpa (D03), espelhados com o verso. A tira de chumbo do corte de estrutura é só o sprite dela: sombra,
    /// espessura, relevo e brilho são do vidro, e a tira nunca vira.
    /// </summary>
    public static class LoosePieceDraws
    {
        /// <summary>Quanto da arte acesa a peça fora do tabuleiro mostra (HTML: FTQ_PISO_LUZ).</summary>
        public const double LitFloor = .4;

        private const double BoardInset = 14; // HTML: ftq_dentroMesa, J por dentro 14 px
        private static readonly double2 ShadowOffset = new double2(7, 12); // HTML: gwRelPeca
        private const double ShadowAlpha = .95;
        private const int ThicknessLayers = 5;
        private const double ThicknessStep = 1.5;
        private const double CleanGlowAlpha = .6; // HTML: limpaBrilho · ,6

        /// <summary>A peça está dentro do tabuleiro, a mais de 14 px da borda (HTML: ftq_dentroMesa).</summary>
        public static bool OnBoard(double2 position)
        {
            var j = TableLayout.Board;
            return position.x > j.x + BoardInset && position.x < j.x + j.z - BoardInset &&
                   position.y > j.y + BoardInset && position.y < j.y + j.w - BoardInset;
        }

        /// <summary>
        /// A arte da peça solta de frente: acesa no tabuleiro, a mistura fora dele, a apagada com a mesa apagada (HTML:
        /// ftq_imgPeca com a peça parada; a transição de 0,06 s entre as duas é do arrastar, D04).
        /// </summary>
        public static LooseArt ArtFor(bool lit, double2 position) =>
            !lit ? LooseArt.Unlit : OnBoard(position) ? LooseArt.Lit : LooseArt.Mixed;

        /// <summary>
        /// Os passos de <paramref name="piece"/>, cujo sprite é <paramref name="sprite"/> (na qualidade
        /// <paramref name="quality"/>) e cujo centro no desenho é <paramref name="center"/>, numa mesa de escala
        /// <paramref name="boardScale"/>; o brilho depende da câmera.
        /// </summary>
        public static IReadOnlyList<LooseDraw> For(LoosePiece piece, PieceSpriteLayout sprite, double2 center,
            double boardScale, double quality, bool lit, SpecularBand.Camera camera)
        {
            var draws = new List<LooseDraw>(8);
            Add(draws, piece, sprite, center, boardScale, quality, lit, camera);
            return draws;
        }

        /// <summary>Como <see cref="For"/>, acrescentando em <paramref name="into"/>.</summary>
        public static void Add(List<LooseDraw> into, LoosePiece piece, PieceSpriteLayout sprite, double2 center,
            double boardScale, double quality, bool lit, SpecularBand.Camera camera)
        {
            var s = boardScale * piece.Scale; // HTML: n = this.s · escalaVis
            // HTML: V, v, S, z: a caixa do sprite em volta do centro da peça, em px da mesa.
            var box = new double4((sprite.X - center.x) * s, (sprite.Y - center.y) * s, sprite.Width * s,
                sprite.Height * s);
            var pos = piece.Position;
            var angle = piece.Angle;
            var b = piece.Fade; // HTML: _desenharPeca, globalAlpha = b em todos os passos
            // D03 · HTML: _desenharPeca da enc: no alvo, sem giro, verso nem gwRelPeca/cvSolta/gwBrilho; a arte acesa
            // (ftq_imgPeca dá a acesa à enc) ou a apagada, a sujeira e o brilho da recém-limpa.
            if (piece.Placed && !piece.IsLead)
            {
                into.Add(new LooseDraw(LooseSprite.Front, lit ? LooseArt.Lit : LooseArt.Unlit, pos, 0, false, box, b,
                    false));
                AddDirt(into, piece, box, b);
                return;
            }

            if (piece.IsLead)
            {
                into.Add(new LooseDraw(LooseSprite.Lead, LooseArt.Lit, pos, angle, false, box, b, false));
                return;
            }

            if (piece.Back)
            {
                into.Add(new LooseDraw(LooseSprite.Back, lit ? LooseArt.Lit : LooseArt.Unlit, pos, angle, true, box, b,
                    false));
                AddDirt(into, piece, box, b);
                return;
            }

            // D03 · HTML: com escalaVis > 1,01, sem gwRelPeca nem o cvSolta: a peça lisa, na escala.
            if (piece.Scale > EnlargedScale)
            {
                into.Add(new LooseDraw(LooseSprite.Front, lit ? LooseArt.Lit : LooseArt.Unlit, pos, angle, false, box,
                    b, false));
                AddSpecular(into, piece, sprite, box, b, lit, camera);
                AddDirt(into, piece, box, b);
                return;
            }

            // HTML: gwRelPeca, a sombra com a margem B = margem / q.
            var shadow = PieceEffectLayout.For(PieceEffect.LooseShadow, sprite.PixelWidth, sprite.PixelHeight,
                quality, 0);
            into.Add(new LooseDraw(LooseSprite.Shadow, LooseArt.Lit, pos + ShadowOffset, angle, false,
                Grow(box, shadow.Margin / quality), ShadowAlpha * b, false));
            for (var k = 1; k <= ThicknessLayers; k++)
                into.Add(new LooseDraw(LooseSprite.Thickness, LooseArt.Lit, pos + new double2(0, k * ThicknessStep),
                    angle, false, box, b, false));

            // HTML: o relevo com a margem E.margem · (S / l.width).
            var relief = PieceEffectLayout.For(PieceEffect.Relief, sprite.PixelWidth, sprite.PixelHeight, quality,
                PieceEffectLayout.ReliefScale(sprite, s));
            into.Add(new LooseDraw(LooseSprite.Relief, ArtFor(lit, pos), pos, angle, false,
                Grow(box, relief.Margin * box.z / sprite.PixelWidth), b, false));

            AddSpecular(into, piece, sprite, box, b, lit, camera);
            AddDirt(into, piece, box, b);
        }

        /// <summary>D03 · acima desta escala a peça perde o relevo, a sombra e a espessura (HTML: escalaVis &gt; 1,01).</summary>
        public const double EnlargedScale = 1.01;

        private static void AddSpecular(List<LooseDraw> into, LoosePiece piece, PieceSpriteLayout sprite, double4 box,
            double b, bool lit, SpecularBand.Camera camera)
        {
            if (!lit) return;
            var band = SpecularBand.ForPiece(camera, piece.Position, piece.Angle, box, sprite.PixelWidth,
                sprite.PixelHeight, b, false, 0);
            if (band.Drawn)
                into.Add(new LooseDraw(LooseSprite.Specular, LooseArt.Lit, piece.Position, piece.Angle, false, box,
                    band.Alpha, true, band));
        }

        // D03 · HTML: _desenharPeca, depois do relevo e do brilho, ainda com o scale(M, 1) do verso: a sujeira (com
        // alfa b, enquanto suja ou úmida) e o brilho da peça recém-limpa (somado, com alfa limpaBrilho · ,6).
        private static void AddDirt(List<LooseDraw> into, LoosePiece piece, double4 box, double b)
        {
            var dirt = piece.Dirt;
            if (dirt != null && (!dirt.Clean || dirt.Active))
                into.Add(new LooseDraw(LooseSprite.Dirt, LooseArt.Lit, piece.Position, piece.Angle, piece.Back, box,
                    b * piece.DirtFade, false));
            if (piece.CleanGlow > 0)
                into.Add(new LooseDraw(LooseSprite.CleanGlow, LooseArt.Lit, piece.Position, piece.Angle, piece.Back,
                    box, piece.CleanGlow * CleanGlowAlpha, true));
        }

        private static double4 Grow(double4 r, double m) => new double4(r.x - m, r.y - m, r.z + m * 2, r.w + m * 2);
    }
}
