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

        private const double FullLight = .99; // HTML: luzT ≥ ,99 dá a acesa

        // D04 · HTML: ftq_imgPeca: com a luz da peça, a acesa a partir de ,99 e a mistura abaixo; sem ela, pela posição.
        private static LooseArt ArtFor(bool lit, LoosePiece piece) =>
            !lit ? LooseArt.Unlit
            : piece.Light is double light ? light >= FullLight ? LooseArt.Lit : LooseArt.Mixed
            : ArtFor(true, piece.Position);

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
            // D04 · HTML: ftq_desloc desloca o desenho (o pairar, o puxão); a arte segue o centro real da peça.
            var pos = piece.Position + piece.Offset;
            var angle = piece.Angle;
            var b = piece.Fade; // HTML: _desenharPeca, globalAlpha = b em todos os passos
            // D04 · HTML: _desenharFx acende: lighter, globalAlpha = a · (1 − r)², drawImage(cv.lit) no alvo, sem giro.
            if (piece.LightUp > 0)
            {
                into.Add(new LooseDraw(piece.IsLead ? LooseSprite.Lead : LooseSprite.Front, LooseArt.Lit,
                    piece.Position, 0, false, box, piece.LightUp, true));
                return;
            }
            // D03 · HTML: _desenharPeca da enc: no alvo, sem giro, verso nem gwRelPeca/cvSolta/gwBrilho; a arte acesa
            // (ftq_imgPeca dá a acesa à enc) ou a apagada, a sujeira e o brilho da recém-limpa.
            // D04 · HTML: a encaixada que assenta vai do ponto do encaixe ao alvo, girando à volta inteira, e quica
            // (scale(g, g)); parada, fica no alvo e sem giro.
            // D04 · HTML: g também tem o afundar da solta (solto) e o respirar da limpa (respira), na arte e no que vem
            // com ela, não na sombra nem na espessura.
            var bounce = piece.Bounce;
            if (piece.Placed && !piece.IsLead)
            {
                into.Add(new LooseDraw(LooseSprite.Front, lit ? LooseArt.Lit : LooseArt.Unlit, pos, angle, false, box, b,
                    false, default, bounce));
                AddDirt(into, piece, box, b, pos, angle, bounce);
                return;
            }

            if (piece.IsLead)
            {
                if (piece.Held) AddHeldLead(into, piece, sprite, box, quality);
                else
                {
                    into.Add(new LooseDraw(LooseSprite.Lead, LooseArt.Lit, pos, angle, false, box, b, false, default,
                        bounce));
                    // D04 · HTML: ftq_sobrePeca, na tira só o pairar (a tira somada com b · ,07 · pairaT).
                    if (lit && piece.Hover > HoverGlowMin)
                        into.Add(new LooseDraw(LooseSprite.Lead, LooseArt.Lit, pos, angle, false, box,
                            b * HoverGlow * piece.Hover, true, default, bounce));
                }
                return;
            }

            if (piece.Held)
            {
                AddHeld(into, piece, sprite, box, quality, lit, camera);
                return;
            }

            if (piece.Back)
            {
                into.Add(new LooseDraw(LooseSprite.Back, lit ? LooseArt.Lit : LooseArt.Unlit, pos, angle, true, box, b,
                    false, default, bounce));
                AddDirt(into, piece, box, b, pos, angle, bounce);
                return;
            }

            // D03 · HTML: com escalaVis > 1,01, sem gwRelPeca nem o cvSolta: a peça lisa, na escala.
            if (piece.Scale > EnlargedScale)
            {
                into.Add(new LooseDraw(LooseSprite.Front, lit ? LooseArt.Lit : LooseArt.Unlit, pos, angle, false, box,
                    b, false, default, bounce));
                AddHover(into, piece, pos, box, b, lit, bounce);
                AddSpecular(into, piece, sprite, box, b, lit, camera, pos, bounce);
                AddDirt(into, piece, box, b, pos, angle, bounce);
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
            into.Add(new LooseDraw(LooseSprite.Relief, ArtFor(lit, piece), pos, angle, false,
                Grow(box, relief.Margin * box.z / sprite.PixelWidth), b, false, default, bounce));

            AddOver(into, piece, pos, angle, box, b, lit, bounce, null);
            AddHover(into, piece, pos, box, b, lit, bounce);
            AddSpecular(into, piece, sprite, box, b, lit, camera, pos, bounce);
            AddDirt(into, piece, box, b, pos, angle, bounce);
        }

        private const double PulseGlow = .28; // HTML: ftq_sobrePeca, lighter com b · ,28 · sin(π · ac2)
        private const double OverMin = .01;

        // D04 · HTML: ftq_sobrePeca, logo depois da arte: na mistura, a acesa por cima com (luzT − ,4) / ,6 (o
        // caminho de ,06 s entre as duas), e o pulso de quando a peça acende, somado.
        private static void AddOver(List<LooseDraw> into, LoosePiece piece, double2 pos, double angle, double4 box,
            double b, bool lit, double scale, double2? stretch)
        {
            if (!lit) return;
            if (piece.Light is double light && light < FullLight)
            {
                var over = (light - LitFloor) / (1 - LitFloor);
                if (over > OverMin)
                    into.Add(new LooseDraw(LooseSprite.Front, LooseArt.Lit, pos, angle, false, box, b * over, false,
                        default, scale, stretch));
            }
            if (piece.Pulse > 0)
                into.Add(new LooseDraw(LooseSprite.Front, LooseArt.Lit, pos, angle, false, box,
                    b * PulseGlow * piece.Pulse, true, default, scale, stretch));
        }

        private const double HoverGlow = .07; // HTML: ftq_sobrePeca, lighter com b · ,07 · pairaT
        private const double HoverGlowMin = .01;

        // D04 · HTML: ftq_sobrePeca, logo depois da arte, com a mesa acesa e de frente: a acesa somada com o pairar.
        private static void AddHover(List<LooseDraw> into, LoosePiece piece, double2 pos, double4 box, double b,
            bool lit, double scale)
        {
            if (lit && piece.Hover > HoverGlowMin)
                into.Add(new LooseDraw(LooseSprite.Front, LooseArt.Lit, pos, piece.Angle, false, box,
                    b * HoverGlow * piece.Hover, true, default, scale));
        }

        private const double LiftShadowAlpha = .55; // HTML: b · ,55 · (1 − ,6C)
        private const double ShadowDim = .6;
        private const double HeldGlowAlpha = .2; // HTML: b · ,2 · C, "lighter"
        private const double ColourReach = 150; // HTML: o2(1 − hypot(w, B) / 150)
        private const double ColourMin = .01;
        private const double MultiplyAlpha = .7; // HTML: I ? ,7 : ,5
        private const double ScreenAlpha = .5;
        private const double ColourScale = 1.22; // HTML: scale(1,22, 1,22)
        private static readonly double2 ColourOffset = new double2(9, 16); // HTML: translate(d + 9, m + 16)

        /// <summary>
        /// D04 · a força da luz colorida da peça na mão em <paramref name="position"/>: 1 dentro do tabuleiro, caindo
        /// até 0 a 150 px dele, vezes ,55 + ,45 · <paramref name="tableLight"/> (HTML: _desenharPeca, C).
        /// </summary>
        public static double ColourLight(double2 position, double tableLight)
        {
            var j = TableLayout.Board;
            var dx = math.max(math.max(j.x - position.x, 0), position.x - (j.x + j.z));
            var dy = math.max(math.max(j.y - position.y, 0), position.y - (j.y + j.w));
            return math.saturate(1 - math.sqrt(dx * dx + dy * dy) / ColourReach) * (.55 + .45 * tableLight);
        }
        private const double LiftGrow = .06; // HTML: scale(1 + ,06K)
        private const double LiftRise = 6; // HTML: m −= 6K
        private static readonly double2 LiftShadowBase = new double2(2, 4); // HTML: translate(d + 2 + 4K, m + 4 + 10K)
        private static readonly double2 LiftShadowRise = new double2(4, 10);

        // D04 · HTML: _desenharPeca com arrastando (s): a sombra ct deslocada e crescida com a subida K, depois a peça
        // 6K acima, girada com a inclinação e crescida, sem gwRelPeca nem relevo: a arte de ftq_imgPeca (acesa no
        // tabuleiro, a mistura fora, a apagada com a mesa apagada), o brilho e a sujeira. A luz colorida sob a peça
        // (C, lt) e a transição de ,06 s entre as artes ficam para depois.
        private static void AddHeld(List<LooseDraw> into, LoosePiece piece, PieceSpriteLayout sprite, double4 box,
            double quality, bool lit, SpecularBand.Camera camera)
        {
            var k = piece.Lift;
            var lifted = 1 + LiftGrow * k;
            var scale = lifted * piece.Bounce; // HTML: scale(1 + ,06K) e depois scale(g, g), só na arte
            var at = piece.Position + piece.Offset; // HTML: ftq_desloc, o puxão para o alvo
            var stretch = new double2(1 + piece.Squash, 1 - piece.Squash); // HTML: scale(1 + _ftqSq, 1 − _ftqSq)
            var angle = piece.Angle + piece.Tilt;
            var b = piece.Fade;
            var c = lit && !piece.Back ? ColourLight(at, piece.TableLight) : 0;
            var shadow = PieceEffectLayout.For(PieceEffect.LiftShadow, sprite.PixelWidth, sprite.PixelHeight,
                quality, 0);
            into.Add(new LooseDraw(LooseSprite.LiftShadow, LooseArt.Lit,
                at + LiftShadowBase + LiftShadowRise * k, angle, piece.Back,
                Grow(box, shadow.Margin / quality), LiftShadowAlpha * b * (1 - ShadowDim * c), false, default, lifted));
            if (c > ColourMin)
            {
                // HTML: lt na posição antes de subir, sem a inclinação, multiply dentro de J e screen fora.
                var glow = PieceEffectLayout.For(PieceEffect.Glow, sprite.PixelWidth, sprite.PixelHeight, quality, 0);
                var j = TableLayout.Board;
                var inside = at.x > j.x && at.x < j.x + j.z && at.y > j.y && at.y < j.y + j.w;
                into.Add(new LooseDraw(LooseSprite.Glow, LooseArt.Lit, at + ColourOffset, piece.Angle, false,
                    Grow(box, glow.Margin / quality), b * (inside ? MultiplyAlpha : ScreenAlpha) * c, false, default,
                    ColourScale, null, inside ? LooseBlend.Multiply : LooseBlend.Screen));
            }

            var pos = at - new double2(0, LiftRise * k);
            if (piece.Back)
            {
                into.Add(new LooseDraw(LooseSprite.Back, lit ? LooseArt.Lit : LooseArt.Unlit, pos, angle, true, box, b,
                    false, default, scale, stretch));
                AddDirt(into, piece, box, b, pos, angle, scale, stretch);
                return;
            }

            var art = ArtFor(lit, piece);
            if (art == LooseArt.Mixed)
            {
                // HTML: ftq_mix, a apagada e por cima a acesa com alfa ,4 (FTQ_PISO_LUZ).
                into.Add(new LooseDraw(LooseSprite.Front, LooseArt.Unlit, pos, angle, false, box, b, false, default,
                    scale, stretch));
                into.Add(new LooseDraw(LooseSprite.Front, LooseArt.Lit, pos, angle, false, box, b * LitFloor, false,
                    default, scale, stretch));
            }
            else
                into.Add(new LooseDraw(LooseSprite.Front, art, pos, angle, false, box, b, false, default, scale, stretch));
            AddOver(into, piece, pos, angle, box, b, lit, scale, stretch);

            if (lit)
            {
                var band = SpecularBand.ForPiece(camera, pos, angle, box, sprite.PixelWidth, sprite.PixelHeight, b,
                    false, 0);
                if (band.Drawn)
                    into.Add(new LooseDraw(LooseSprite.Specular, LooseArt.Lit, pos, angle, false, box, band.Alpha,
                        true, band, scale, stretch));
            }
            AddDirt(into, piece, box, b, pos, angle, scale, stretch, c > ColourMin ? b * HeldGlowAlpha * c : 0);
        }

        // D04 · HTML: _desenharPeca com arrastando e tipo "chumbo": a sombra erguida da tira e a tira subindo, sem a
        // luz colorida nem o brilho (só vidro).
        private static void AddHeldLead(List<LooseDraw> into, LoosePiece piece, PieceSpriteLayout sprite, double4 box,
            double quality)
        {
            var k = piece.Lift;
            var scale = 1 + LiftGrow * k;
            var at = piece.Position + piece.Offset;
            var angle = piece.Angle + piece.Tilt;
            var b = piece.Fade;
            var g = piece.Bounce;
            var shadow = PieceEffectLayout.For(PieceEffect.LiftShadow, sprite.PixelWidth, sprite.PixelHeight,
                quality, 0);
            into.Add(new LooseDraw(LooseSprite.LiftShadow, LooseArt.Lit, at + LiftShadowBase + LiftShadowRise * k,
                angle, false, Grow(box, shadow.Margin / quality), LiftShadowAlpha * b, false, default, scale));
            into.Add(new LooseDraw(LooseSprite.Lead, LooseArt.Lit, at - new double2(0, LiftRise * k), angle, false,
                box, b, false, default, scale * g, new double2(1 + piece.Squash, 1 - piece.Squash)));
        }

        /// <summary>D03 · acima desta escala a peça perde o relevo, a sombra e a espessura (HTML: escalaVis &gt; 1,01).</summary>
        public const double EnlargedScale = 1.01;

        private static void AddSpecular(List<LooseDraw> into, LoosePiece piece, PieceSpriteLayout sprite, double4 box,
            double b, bool lit, SpecularBand.Camera camera, double2 pos, double scale)
        {
            if (!lit) return;
            var band = SpecularBand.ForPiece(camera, pos, piece.Angle, box, sprite.PixelWidth,
                sprite.PixelHeight, b, false, 0);
            if (band.Drawn)
                into.Add(new LooseDraw(LooseSprite.Specular, LooseArt.Lit, pos, piece.Angle, false, box,
                    band.Alpha, true, band, scale));
        }

        // D03 · HTML: _desenharPeca, depois do relevo e do brilho, ainda com o scale(M, 1) do verso: a sujeira (com
        // alfa b, enquanto suja ou úmida) e o brilho da peça recém-limpa (somado, com alfa limpaBrilho · ,6); sem ele,
        // o da peça na mão perto do tabuleiro (heldGlow, D04).
        private static void AddDirt(List<LooseDraw> into, LoosePiece piece, double4 box, double b) =>
            AddDirt(into, piece, box, b, piece.Position, piece.Angle, 1);

        private static void AddDirt(List<LooseDraw> into, LoosePiece piece, double4 box, double b, double2 pos,
            double angle, double scale, double2? stretch = null, double heldGlow = 0)
        {
            var dirt = piece.Dirt;
            if (dirt != null && (!dirt.Clean || dirt.Active))
                into.Add(new LooseDraw(LooseSprite.Dirt, LooseArt.Lit, pos, angle, piece.Back, box,
                    b * piece.DirtFade, false, default, scale, stretch));
            if (piece.CleanGlow > 0)
                into.Add(new LooseDraw(LooseSprite.CleanGlow, LooseArt.Lit, pos, angle, piece.Back,
                    box, piece.CleanGlow * CleanGlowAlpha, true, default, scale, stretch));
            else if (heldGlow > 0)
                // D04 · HTML: sem limpaBrilho, a peça na mão perto do tabuleiro soma a acesa com b · ,2 · C.
                into.Add(new LooseDraw(LooseSprite.CleanGlow, LooseArt.Lit, pos, angle, piece.Back, box, heldGlow,
                    true, default, scale, stretch));
        }

        private static double4 Grow(double4 r, double m) => new double4(r.x - m, r.y - m, r.z + m * 2, r.w + m * 2);
    }
}
