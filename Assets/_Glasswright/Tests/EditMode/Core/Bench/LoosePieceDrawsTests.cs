using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · o que a mesa desenha para uma peça solta parada (HTML: _desenharPeca sem arrastar): a sombra e as cinco
    /// camadas da espessura (gwRelPeca), o relevo (Hc, cvSolta) da arte acesa, da mistura fora do tabuleiro
    /// (ftq_imgPeca) ou da apagada, o brilho (gwBrilho) e, virada, só o verso espelhado.
    /// </summary>
    public sealed class LoosePieceDrawsTests
    {
        private const double Tolerance = 1e-9;
        private static readonly SpecularBand.Camera Camera = new SpecularBand.Camera(1, 0, 0);

        private static (StainedGlass glass, CutPiece piece, PieceSpriteLayout sprite, double2 center, double s) Piece()
        {
            var glass = HtmlWindows.Get("V04");
            var cut = CutGenerator.Generate(glass, CutKind.Classic, 48);
            var p = cut.Pieces[5];
            return (glass, p.Piece, PieceSpriteLayout.For(glass, p.Piece, 1), p.Traits.Center,
                PieceSpriteLayout.BoardScale(glass));
        }

        [TestCase(574, 500, false)]
        [TestCase(574.5, 500, true)]
        [TestCase(1345.5, 925.5, true)]
        [TestCase(1346, 500, false)]
        [TestCase(900, 154, false)]
        public void OnBoard_FourteenPixelsInsideTheBoard(double x, double y, bool expected) =>
            Assert.AreEqual(expected, LoosePieceDraws.OnBoard(new double2(x, y)));

        [Test]
        public void ArtFor_LitTable_LitOnTheBoardAndMixedOutside()
        {
            Assert.AreEqual(LooseArt.Lit, LoosePieceDraws.ArtFor(true, new double2(900, 500)));
            Assert.AreEqual(LooseArt.Mixed, LoosePieceDraws.ArtFor(true, new double2(200, 500)));
            Assert.AreEqual(LooseArt.Unlit, LoosePieceDraws.ArtFor(false, new double2(900, 500)));
        }

        [Test]
        public void For_HeldPiece_RaisedShadowThenThePieceUpTiltedAndBigger()
        {
            // D04 · HTML: _desenharPeca com arrastando: a sombra ct em (2 + 4K, 4 + 10K), alfa ,55, escala 1 + ,06K;
            // a peça 6K acima, girada com a inclinação e na mesma escala, sem gwRelPeca nem relevo; fora do
            // tabuleiro, a mistura (a apagada e ,4 da acesa por cima).
            var (_, piece, sprite, center, s) = Piece();
            var pos = new double2(300, 400);
            const double tilt = .02;
            var draws = LoosePieceDraws.For(new LoosePiece(5, pos, .5, false, held: true, lift: 1, tilt: tilt),
                sprite, center, s, 1, true, Camera);

            double v = (sprite.X - center.x) * s, w = (sprite.Y - center.y) * s;
            double sw = sprite.Width * s, sh = sprite.Height * s;
            Assert.IsFalse(draws.Any(d => d.Sprite == LooseSprite.Thickness || d.Sprite == LooseSprite.Relief ||
                                          d.Sprite == LooseSprite.Shadow));

            var shadow = draws[0];
            Assert.AreEqual(LooseSprite.LiftShadow, shadow.Sprite);
            Assert.AreEqual(300 + 6, shadow.Position.x, Tolerance);
            Assert.AreEqual(400 + 14, shadow.Position.y, Tolerance);
            Assert.AreEqual(.5 + tilt, shadow.Angle, Tolerance);
            Assert.AreEqual(1.06, shadow.Scale, Tolerance);
            Assert.AreEqual(.55, shadow.Alpha, Tolerance);
            const double m = 10; // ct: margem ceil(10q) / q
            Assert.AreEqual(v - m, shadow.Rect.x, Tolerance);
            Assert.AreEqual(w - m, shadow.Rect.y, Tolerance);
            Assert.AreEqual(sw + 2 * m, shadow.Rect.z, Tolerance);
            Assert.AreEqual(sh + 2 * m, shadow.Rect.w, Tolerance);

            var unlit = draws[1];
            Assert.AreEqual(LooseSprite.Front, unlit.Sprite);
            Assert.AreEqual(LooseArt.Unlit, unlit.Art);
            Assert.AreEqual(1, unlit.Alpha, Tolerance);
            Assert.AreEqual(394, unlit.Position.y, Tolerance);
            Assert.AreEqual(.5 + tilt, unlit.Angle, Tolerance);
            Assert.AreEqual(1.06, unlit.Scale, Tolerance);
            var lit = draws[2];
            Assert.AreEqual(LooseSprite.Front, lit.Sprite);
            Assert.AreEqual(LooseArt.Lit, lit.Art);
            Assert.AreEqual(LoosePieceDraws.LitFloor, lit.Alpha, Tolerance);
            Assert.IsFalse(lit.Additive);

            var onBoard = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false, held: true, lift: 1),
                sprite, center, s, 1, true, Camera);
            Assert.AreEqual(1, onBoard.Count(d => d.Sprite == LooseSprite.Front), "no tabuleiro, só a acesa");
            Assert.AreEqual(LooseArt.Lit, onBoard.First(d => d.Sprite == LooseSprite.Front).Art);

            var low = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, held: true, lift: 0), sprite, center, s, 1,
                false, Camera);
            Assert.AreEqual(302, low[0].Position.x, Tolerance, "no chão: (2, 4)");
            Assert.AreEqual(404, low[0].Position.y, Tolerance);
            Assert.AreEqual(1, low[0].Scale, Tolerance);
            Assert.AreEqual(400, low[1].Position.y, Tolerance);
        }

        [Test]
        public void For_HeldNearTheBoard_ColourLightBetweenTheShadowAndThePiece()
        {
            // D04 · HTML: _desenharPeca com arrastando: C = o2(1 − dist(peça, J) / 150) · (,55 + ,45 · luzMesa); a
            // sombra cai para ,55 · (1 − ,6C) e, com C > ,01, a luz colorida (lt) em (d + 9, m + 16), girada sem a
            // inclinação, scale(1,22), multiply com ,7C dentro de J e screen com ,5C fora.
            var (_, piece, sprite, center, s) = Piece();
            var j = TableLayout.Board;
            var glow = PieceEffectLayout.For(PieceEffect.Glow, sprite.PixelWidth, sprite.PixelHeight, 1, 0);
            var on = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), .5, false, held: true, lift: 1,
                tilt: .02, tableLight: 1), sprite, center, s, 1, true, Camera);
            Assert.AreEqual(LooseSprite.LiftShadow, on[0].Sprite);
            Assert.AreEqual(.55 * (1 - .6), on[0].Alpha, Tolerance);
            var light = on[1];
            Assert.AreEqual(LooseSprite.Glow, light.Sprite);
            Assert.AreEqual(LooseBlend.Multiply, light.Blend);
            Assert.AreEqual(.7, light.Alpha, Tolerance);
            Assert.AreEqual(new double2(909, 516), light.Position, "HTML: translate(d + 9, m + 16), antes de subir 6K");
            Assert.AreEqual(.5, light.Angle, Tolerance, "sem a inclinação");
            Assert.AreEqual(1.22, light.Scale, Tolerance);
            Assert.IsFalse(light.Mirrored);
            var box = on[2].Rect;
            Assert.AreEqual(box.x - glow.Margin, light.Rect.x, Tolerance);
            Assert.AreEqual(box.z + glow.Margin * 2, light.Rect.z, Tolerance);
            Assert.AreEqual(LooseSprite.Front, on[2].Sprite);
            // HTML: sem limpaBrilho, C > ,01 soma a arte acesa com ,2C por último, no mesmo lugar da peça.
            var lit = on[on.Count - 1];
            Assert.AreEqual(LooseSprite.CleanGlow, lit.Sprite);
            Assert.IsTrue(lit.Additive);
            Assert.AreEqual(.2, lit.Alpha, Tolerance);
            Assert.AreEqual(on[2].Position, lit.Position);
            Assert.AreEqual(on[2].Angle, lit.Angle, Tolerance);
            Assert.AreEqual(on[2].Scale, lit.Scale, Tolerance);
            var cleaned = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), .5, false, held: true, lift: 1,
                cleanGlow: .5, tableLight: 1), sprite, center, s, 1, true, Camera);
            Assert.AreEqual(1, cleaned.Count(d => d.Sprite == LooseSprite.CleanGlow), "o limpaBrilho vence");
            Assert.AreEqual(.3, cleaned[cleaned.Count - 1].Alpha, Tolerance);

            var outside = new double2(j.x - 75, j.y + j.w / 2);
            var c = .5 * (.55 + .45 * .5);
            var off = LoosePieceDraws.For(new LoosePiece(5, outside, 0, false, held: true, lift: 1, tableLight: .5),
                sprite, center, s, 1, true, Camera);
            Assert.AreEqual(.55 * (1 - .6 * c), off[0].Alpha, Tolerance);
            Assert.AreEqual(LooseBlend.Screen, off[1].Blend);
            Assert.AreEqual(.5 * c, off[1].Alpha, Tolerance);
            Assert.AreEqual(.2 * c, off[off.Count - 1].Alpha, Tolerance);

            var far = LoosePieceDraws.For(new LoosePiece(5, new double2(j.x - 150, outside.y), 0, false, held: true,
                lift: 1, tableLight: 1), sprite, center, s, 1, true, Camera);
            Assert.IsFalse(far.Any(d => d.Sprite == LooseSprite.Glow || d.Sprite == LooseSprite.CleanGlow),
                "a 150 px, C = 0");
            Assert.AreEqual(.55, far[0].Alpha, Tolerance);

            Assert.IsFalse(LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, true, held: true, lift: 1,
                tableLight: 1), sprite, center, s, 1, true, Camera).Any(d => d.Sprite == LooseSprite.Glow), "virada");
            Assert.IsFalse(LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false, held: true, lift: 1,
                tableLight: 1), sprite, center, s, 1, false, Camera).Any(d => d.Sprite == LooseSprite.Glow), "apagada");
            Assert.IsFalse(LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false, tableLight: 1),
                sprite, center, s, 1, true, Camera).Any(d => d.Sprite == LooseSprite.Glow), "parada");
        }

        [Test]
        public void For_PieceLightAndPulse_MixThenTheLitOverItThenThePulse()
        {
            // D04 · HTML: ftq_imgPeca com luzT < ,99 dá a mistura, e ftq_sobrePeca põe a acesa por cima com
            // (luzT − ,4) / ,6, e o pulso somado com ,28 · sin; com luzT ≥ ,99, só a acesa.
            var (_, piece, sprite, center, s) = Piece();
            var pos = new double2(560, 500);
            var resting = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, light: .7, pulse: .5), sprite, center,
                s, 1, true, Camera);
            var relief = resting.ToList().FindIndex(d => d.Sprite == LooseSprite.Relief);
            Assert.AreEqual(LooseArt.Mixed, resting[relief].Art);
            var over = resting[relief + 1];
            Assert.AreEqual(LooseSprite.Front, over.Sprite);
            Assert.AreEqual(LooseArt.Lit, over.Art);
            Assert.IsFalse(over.Additive);
            Assert.AreEqual(.5, over.Alpha, Tolerance);
            var pulse = resting[relief + 2];
            Assert.IsTrue(pulse.Additive);
            Assert.AreEqual(.28 * .5, pulse.Alpha, Tolerance);

            var full = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, light: .995), sprite, center, s, 1, true,
                Camera);
            Assert.AreEqual(LooseArt.Lit, full.First(d => d.Sprite == LooseSprite.Relief).Art, "fora do tabuleiro, mas já acesa");
            Assert.IsFalse(full.Any(d => d.Sprite == LooseSprite.Front));

            var held = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false, held: true, lift: 1,
                light: .7), sprite, center, s, 1, true, Camera).Where(d => d.Sprite == LooseSprite.Front).ToList();
            Assert.AreEqual(3, held.Count, "na mão: a apagada, a acesa com ,4 e a acesa com a luz");
            Assert.AreEqual(LooseArt.Unlit, held[0].Art);
            Assert.AreEqual(.5, held[2].Alpha, Tolerance);

            var dark = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, light: .7, pulse: .5), sprite, center, s,
                1, false, Camera);
            Assert.IsFalse(dark.Any(d => d.Sprite == LooseSprite.Front), "com a mesa apagada, nada disso");
        }

        [Test]
        public void For_OffsetHoverAndSquash_DrawnShiftedGlowingAndSqueezed()
        {
            // D04 · HTML: ftq_desloc desloca o desenho (o x real decide a arte); ftq_sobrePeca soma a acesa com
            // ,07 · pairaT na peça parada; a peça na mão aperta com scale(1 + sq, 1 − sq), mas a sombra não.
            var (_, piece, sprite, center, s) = Piece();
            var pos = new double2(560, 500); // fora do tabuleiro: mistura
            var resting = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, hover: .5,
                offset: new double2(0, -2)), sprite, center, s, 1, true, Camera);
            Assert.AreEqual(LooseArt.Mixed, resting.First(d => d.Sprite == LooseSprite.Relief).Art);
            Assert.AreEqual(498, resting.First(d => d.Sprite == LooseSprite.Relief).Position.y, Tolerance);
            var glow = resting.Single(d => d.Sprite == LooseSprite.Front);
            Assert.IsTrue(glow.Additive);
            Assert.AreEqual(LooseArt.Lit, glow.Art);
            Assert.AreEqual(.07 * .5, glow.Alpha, Tolerance);
            var after = resting.ToList().IndexOf(glow);
            Assert.AreEqual(LooseSprite.Relief, resting[after - 1].Sprite, "logo depois do relevo");

            var held = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false, held: true, lift: 1,
                hover: 1, squash: .02), sprite, center, s, 1, true, Camera);
            Assert.AreEqual(new double2(1, 1), held[0].Stretch, "a sombra não aperta");
            var front = held.First(d => d.Sprite == LooseSprite.Front);
            Assert.AreEqual(1.02, front.Stretch.x, Tolerance);
            Assert.AreEqual(.98, front.Stretch.y, Tolerance);
            Assert.IsFalse(held.Any(d => d.Sprite == LooseSprite.Front && d.Additive), "na mão não paira");
        }

        [Test]
        public void For_FrontOfAPiece_ShadowThicknessAndRelief()
        {
            var (_, piece, sprite, center, s) = Piece();
            var pos = new double2(300, 400);
            var draws = LoosePieceDraws.For(new LoosePiece(5, pos, math.PI / 2, false), sprite, center, s, 1,
                false, Camera);

            double v = (sprite.X - center.x) * s, w = (sprite.Y - center.y) * s;
            double sw = sprite.Width * s, sh = sprite.Height * s;
            var b = math.ceil(13.0) / 1; // gwSombraC: margem ceil(13q), dividida por q
            Assert.AreEqual(7, draws.Count, "apagada: sem brilho");

            var shadow = draws[0];
            Assert.AreEqual(LooseSprite.Shadow, shadow.Sprite);
            AssertClose(pos + new double2(7, 12), shadow.Position);
            Assert.AreEqual(math.PI / 2, shadow.Angle, Tolerance);
            AssertClose(new double4(v - b, w - b, sw + b * 2, sh + b * 2), shadow.Rect);
            Assert.AreEqual(.95, shadow.Alpha, Tolerance);

            for (var k = 1; k <= 5; k++)
            {
                var t = draws[k];
                Assert.AreEqual(LooseSprite.Thickness, t.Sprite);
                AssertClose(pos + new double2(0, k * 1.5), t.Position);
                AssertClose(new double4(v, w, sw, sh), t.Rect);
                Assert.AreEqual(1, t.Alpha, Tolerance);
            }

            var relief = draws[6];
            Assert.AreEqual(LooseSprite.Relief, relief.Sprite);
            Assert.AreEqual(LooseArt.Unlit, relief.Art);
            Assert.IsFalse(relief.Mirrored);
            var r = math.ceil(6 * PieceEffectLayout.ReliefScale(sprite, s)) * sw / sprite.PixelWidth;
            AssertClose(pos, relief.Position);
            AssertClose(new double4(v - r, w - r, sw + r * 2, sh + r * 2), relief.Rect);
            Assert.IsTrue(draws.All(d => !d.Additive));
        }

        [Test]
        public void For_LitWithTheBandOverThePiece_AddsTheSpecular()
        {
            var (_, piece, sprite, center, s) = Piece();
            // A faixa passa pelo meio da peça quando o centro da caixa cai em x + y = 0 na tela.
            double v = (sprite.X - center.x) * s, w = (sprite.Y - center.y) * s;
            double sw = sprite.Width * s, sh = sprite.Height * s;
            var pos = new double2(300 - (v + sw / 2), -300 - (w + sh / 2));
            var draws = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false), sprite, center, s, 1, true,
                Camera);

            Assert.AreEqual(8, draws.Count);
            Assert.AreEqual(LooseArt.Mixed, draws[6].Art, "fora do tabuleiro");
            var band = draws[7];
            Assert.AreEqual(LooseSprite.Specular, band.Sprite);
            Assert.IsTrue(band.Additive);
            var expected = SpecularBand.ForPiece(Camera, pos, 0, new double4(v, w, sw, sh), sprite.PixelWidth,
                sprite.PixelHeight, 1, false, 0);
            Assert.IsTrue(expected.Drawn);
            Assert.AreEqual(expected.Alpha, band.Alpha, Tolerance);
            AssertClose(expected.Start, band.Band.Start);
            AssertClose(new double4(v, w, sw, sh), band.Rect);
        }

        [Test]
        public void For_FlippedPiece_OnlyTheMirroredBack()
        {
            var (_, piece, sprite, center, s) = Piece();
            var pos = new double2(900, 500);
            var lit = LoosePieceDraws.For(new LoosePiece(5, pos, math.PI, true), sprite, center, s, 1, true,
                Camera);
            Assert.AreEqual(1, lit.Count);
            Assert.AreEqual(LooseSprite.Back, lit[0].Sprite);
            Assert.AreEqual(LooseArt.Lit, lit[0].Art);
            Assert.IsTrue(lit[0].Mirrored);
            Assert.AreEqual(math.PI, lit[0].Angle, Tolerance);
            AssertClose(pos, lit[0].Position);

            // Virada, a mistura fora do tabuleiro não vale: o verso é da arte acesa (HTML: cvVerso.lit).
            var outside = LoosePieceDraws.For(new LoosePiece(5, new double2(100, 100), 0, true), sprite,
                center, s, 1, true, Camera);
            Assert.AreEqual(LooseArt.Lit, outside[0].Art);
            var unlit = LoosePieceDraws.For(new LoosePiece(5, pos, 0, true), sprite, center, s, 1, false,
                Camera);
            Assert.AreEqual(LooseArt.Unlit, unlit[0].Art);
        }

        private static DirtMask Mask(bool clean = false) =>
            new DirtMask(Enumerable.Repeat(true, DirtMask.Cells).ToList(), 5, DirtKind.Soot, clean);

        [Test]
        public void For_DirtyPiece_TheDirtOverTheSpriteBoxAfterTheSpecular()
        {
            // HTML: _desenharPeca, depois do gwBrilho: drawImage(suja.desenharOverlay(…), V, v, S, z) com alfa b.
            var (_, _, sprite, center, s) = Piece();
            var pos = new double2(900, 500);
            var dirt = Mask();
            var draws = LoosePieceDraws.For(new LoosePiece(5, pos, .3, false, fade: .5, dirt: dirt), sprite, center, s,
                1, true, Camera);
            var last = draws[draws.Count - 1];
            Assert.AreEqual(LooseSprite.Dirt, last.Sprite);
            Assert.AreEqual(LooseSprite.Specular, draws[draws.Count - 2].Sprite);
            Assert.AreEqual(.5, last.Alpha, Tolerance);
            Assert.IsFalse(last.Additive);
            Assert.IsFalse(last.Mirrored);
            Assert.AreEqual(.3, last.Angle, Tolerance);
            AssertClose(new double4((sprite.X - center.x) * s, (sprite.Y - center.y) * s, sprite.Width * s,
                sprite.Height * s), last.Rect);
        }

        [Test]
        public void For_CleanMask_DirtOnlyWhileStillActive()
        {
            var (_, _, sprite, center, s) = Piece();
            var pos = new double2(900, 500);
            var clean = Mask(true);
            Assert.IsFalse(LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, dirt: clean), sprite, center, s, 1,
                true, Camera).Any(d => d.Sprite == LooseSprite.Dirt));

            // HTML: o.suja && (!o.suja.limpa || o.suja.ativo): ainda úmida, a máscara limpa segue desenhada.
            var wet = Mask();
            wet.Rub(.5, .5, .2, .2);
            wet.CleanAll();
            Assert.IsTrue(wet.Clean && wet.Active);
            Assert.IsTrue(LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, dirt: wet), sprite, center, s, 1, true,
                Camera).Any(d => d.Sprite == LooseSprite.Dirt));
        }

        [Test]
        public void For_FlippedDirtyPiece_DirtMirroredOverTheBack()
        {
            var (_, _, sprite, center, s) = Piece();
            var draws = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, true, dirt: Mask()), sprite,
                center, s, 1, false, Camera);
            Assert.AreEqual(2, draws.Count);
            Assert.AreEqual(LooseSprite.Back, draws[0].Sprite);
            Assert.AreEqual(LooseSprite.Dirt, draws[1].Sprite);
            Assert.IsTrue(draws[1].Mirrored);
        }

        [Test]
        public void For_CleanGlow_TheLitArtAddedLastWithoutTheFade()
        {
            // HTML: limpaBrilho > 0: lighter, globalAlpha = limpaBrilho · ,6, drawImage(i.lit, V, v, S, z).
            var (_, _, sprite, center, s) = Piece();
            var draws = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, true, fade: .5,
                cleanGlow: .5), sprite, center, s, 1, true, Camera);
            var glow = draws[draws.Count - 1];
            Assert.AreEqual(LooseSprite.CleanGlow, glow.Sprite);
            Assert.IsTrue(glow.Additive);
            Assert.IsTrue(glow.Mirrored);
            Assert.AreEqual(.3, glow.Alpha, Tolerance);
            Assert.IsFalse(LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false), sprite, center, s,
                1, true, Camera).Any(d => d.Sprite == LooseSprite.CleanGlow));
        }

        private static void AssertClose(double2 expected, double2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-6);
            Assert.AreEqual(expected.y, actual.y, 1e-6);
        }

        private static void AssertClose(double4 expected, double4 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-6);
            Assert.AreEqual(expected.y, actual.y, 1e-6);
            Assert.AreEqual(expected.z, actual.z, 1e-6);
            Assert.AreEqual(expected.w, actual.w, 1e-6);
        }

        [Test]
        public void For_HeldLeadStrip_RaisedShadowThenTheStripUpTiltedAndBigger()
        {
            // D04 · HTML: _desenharPeca com arrastando e tipo "chumbo": a sombra ct da tira em (d + 2 + 4K, m + 4 + 10K)
            // com ,55 e escala 1 + ,06K, e a tira 6K acima com a inclinação, a escala e o aperto; sem a luz colorida
            // (só vidro).
            var glass = HtmlWindows.Get("V05");
            var cut = CutGenerator.Generate(glass, CutKind.Structure, 48);
            var lines = cut.Panels[3].Lines;
            var sprite = PieceSpriteLayout.ForLines(glass, lines, 1);
            var center = TablePieceShape.LeadCenter(lines);
            var s = PieceSpriteLayout.BoardScale(glass);
            var pos = new double2(900, 500);
            var draws = LoosePieceDraws.For(new LoosePiece(3, pos, .5, false, true, held: true, lift: 1, tilt: .02,
                squash: .03, tableLight: 1), sprite, center, s, 1, true, Camera);

            Assert.AreEqual(2, draws.Count);
            var shadow = draws[0];
            Assert.AreEqual(LooseSprite.LiftShadow, shadow.Sprite);
            Assert.AreEqual(.55, shadow.Alpha, Tolerance);
            AssertClose(pos + new double2(6, 14), shadow.Position);
            Assert.AreEqual(.52, shadow.Angle, Tolerance);
            Assert.AreEqual(1.06, shadow.Scale, Tolerance);
            var margin = PieceEffectLayout.For(PieceEffect.LiftShadow, sprite.PixelWidth, sprite.PixelHeight, 1, 0)
                .Margin;
            var strip = draws[1];
            Assert.AreEqual(strip.Rect.x - margin, shadow.Rect.x, Tolerance);
            Assert.AreEqual(strip.Rect.w + margin * 2, shadow.Rect.w, Tolerance);
            Assert.AreEqual(LooseSprite.Lead, strip.Sprite);
            AssertClose(pos - new double2(0, 6), strip.Position);
            Assert.AreEqual(.52, strip.Angle, Tolerance);
            Assert.AreEqual(1.06, strip.Scale, Tolerance);
            AssertClose(new double2(1.03, .97), strip.Stretch);
            Assert.AreEqual(1, strip.Alpha, Tolerance);
        }

        [Test]
        public void For_HoveredLeadStrip_TheStripAddedOverItself()
        {
            // D04 · HTML: ftq_sobrePeca com tipo "chumbo" (ftq_imgPeca devolve i.lit, sem luzT nem pulso): só o pairar,
            // a tira somada com b · ,07 · pairaT, com a mesa acesa e fora da mão.
            var glass = HtmlWindows.Get("V05");
            var cut = CutGenerator.Generate(glass, CutKind.Structure, 48);
            var lines = cut.Panels[3].Lines;
            var sprite = PieceSpriteLayout.ForLines(glass, lines, 1);
            var center = TablePieceShape.LeadCenter(lines);
            var s = PieceSpriteLayout.BoardScale(glass);
            var pos = new double2(250, 600);
            var draws = LoosePieceDraws.For(new LoosePiece(3, pos, .5, false, true, fade: .5, hover: .8,
                offset: new double2(0, -2)), sprite, center, s, 1, true, Camera);

            Assert.AreEqual(2, draws.Count);
            var glow = draws[1];
            Assert.AreEqual(LooseSprite.Lead, glow.Sprite);
            Assert.IsTrue(glow.Additive);
            Assert.AreEqual(.5 * .07 * .8, glow.Alpha, Tolerance);
            AssertClose(draws[0].Position, glow.Position);
            Assert.AreEqual(.5, glow.Angle, Tolerance);

            Assert.AreEqual(1, LoosePieceDraws.For(new LoosePiece(3, pos, .5, false, true, hover: .8), sprite, center,
                s, 1, false, Camera).Count, "apagada");
            Assert.AreEqual(1, LoosePieceDraws.For(new LoosePiece(3, pos, .5, false, true, hover: .01), sprite, center,
                s, 1, true, Camera).Count, "até ,01");
            Assert.IsFalse(LoosePieceDraws.For(new LoosePiece(3, pos, .5, false, true, held: true, lift: 1, hover: .8),
                sprite, center, s, 1, true, Camera).Any(d => d.Additive), "na mão");
        }

        [Test]
        public void For_LeadStrip_OnlyTheStripSprite()
        {
            // HTML: _desenharPeca com tipo "chumbo": sem gwRelPeca, relevo nem brilho (só vidro); a tira nunca vira.
            var glass = HtmlWindows.Get("V05");
            var cut = CutGenerator.Generate(glass, CutKind.Structure, 48);
            var lines = cut.Panels[3].Lines;
            var sprite = PieceSpriteLayout.ForLines(glass, lines, 1);
            var center = TablePieceShape.LeadCenter(lines);
            var s = PieceSpriteLayout.BoardScale(glass);
            var pos = new double2(250, 600);
            var draws = LoosePieceDraws.For(new LoosePiece(3, pos, math.PI, false, true), sprite, center, s, 1, true,
                Camera);

            Assert.AreEqual(1, draws.Count);
            var d = draws[0];
            Assert.AreEqual(LooseSprite.Lead, d.Sprite);
            Assert.AreEqual(LooseArt.Lit, d.Art);
            AssertClose(pos, d.Position);
            Assert.AreEqual(math.PI, d.Angle, Tolerance);
            Assert.IsFalse(d.Mirrored);
            Assert.IsFalse(d.Additive);
            Assert.AreEqual(1, d.Alpha, Tolerance);
            AssertClose(new double4((sprite.X - center.x) * s, (sprite.Y - center.y) * s, sprite.Width * s,
                sprite.Height * s), d.Rect);
        }

        [Test]
        public void For_FadedPiece_EveryStepTakesTheFade()
        {
            // HTML: _desenharPeca, globalAlpha = b em todos os passos (gwRelPeca: sombra al·,95 e espessura al; arte;
            // gwBrilho b·(,11 + …)).
            var (_, piece, sprite, center, s) = Piece();
            var camera = new SpecularBand.Camera(1, 0, 0);
            for (var x = 200; x < 1800; x += 7)
            {
                var pos = new double2(x, 500);
                var plain = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false), sprite, center, s, 1, true, camera);
                var faded = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, fade: .32), sprite, center, s, 1,
                    true, camera);
                Assert.AreEqual(plain.Count, faded.Count);
                for (var k = 0; k < plain.Count; k++)
                    Assert.AreEqual(plain[k].Alpha * .32, faded[k].Alpha, Tolerance, $"passo {k} em x {x}");
                if (plain.Count == 8) return;
            }

            Assert.Fail("nenhuma posição com o brilho");
        }

        [Test]
        public void For_FadedBack_TheBackTakesTheFade()
        {
            var (_, piece, sprite, center, s) = Piece();
            var draws = LoosePieceDraws.For(new LoosePiece(5, new double2(300, 400), 0, true, fade: .45), sprite,
                center, s, 1, true, Camera);
            Assert.AreEqual(1, draws.Count);
            Assert.AreEqual(.45, draws[0].Alpha, Tolerance);
        }
    
        [Test]
        public void For_EnlargedInTheCleaningTray_PlainPieceAtItsScale()
        {
            // D03 · HTML: _desenharPeca com escalaVis > 1,01: sem gwRelPeca nem cvSolta, n = s · escalaVis.
            var (_, piece, sprite, center, s) = Piece();
            var pos = new double2(700, 480);
            var draws = LoosePieceDraws.For(new LoosePiece(5, pos, 0, false, scale: 2.5), sprite, center, s, 1, false,
                Camera);
            Assert.AreEqual(1, draws.Count);
            Assert.AreEqual(LooseSprite.Front, draws[0].Sprite);
            Assert.AreEqual(LooseArt.Unlit, draws[0].Art);
            var k = s * 2.5;
            AssertClose(new double4((sprite.X - center.x) * k, (sprite.Y - center.y) * k, sprite.Width * k,
                sprite.Height * k), draws[0].Rect);
        }

        [Test]
        public void For_ScaleAtTheThreshold_KeepsTheRelief()
        {
            var (_, piece, sprite, center, s) = Piece();
            var draws = LoosePieceDraws.For(new LoosePiece(5, new double2(300, 400), 0, false, scale: 1.01), sprite,
                center, s, 1, false, Camera);
            Assert.AreEqual(LooseSprite.Relief, draws.Last().Sprite);
        }
    
        [Test]
        public void For_PlacedDirtyPiece_PlainLitArtAtTheTargetThenTheDirt()
        {
            // D03 · HTML: desenhar, as enc sujas fora da camada: _desenharPeca no alvo, sem giro, verso, relevo nem brilho.
            var (_, piece, sprite, center, s) = Piece();
            var mask = new DirtMask(Enumerable.Repeat(true, DirtMask.Side * DirtMask.Side).ToArray(), 1, DirtKind.Soot);
            var target = new double2(900, 500);
            var draws = LoosePieceDraws.For(new LoosePiece(5, target, 0, false, dirt: mask, placed: true), sprite,
                center, s, 1, true, Camera);
            Assert.AreEqual(new[] { LooseSprite.Front, LooseSprite.Dirt }, draws.Select(d => d.Sprite).ToArray());
            Assert.AreEqual(LooseArt.Lit, draws[0].Art);
            AssertClose(target, draws[0].Position);
            Assert.AreEqual(0, draws[0].Angle, Tolerance);
            AssertClose(new double4((sprite.X - center.x) * s, (sprite.Y - center.y) * s, sprite.Width * s,
                sprite.Height * s), draws[0].Rect);
        }
    
        [Test]
        public void For_SettlingPlacedPiece_AtThePoseTurnedAndBouncing()
        {
            // D04 · HTML: desenhar, a enc com settle fora da camada: _desenharPeca em (d, m, h) do assentar, scale(g, g).
            var (_, piece, sprite, center, s) = Piece();
            var at = new double2(905, 498);
            var draws = LoosePieceDraws.For(new LoosePiece(5, at, .1, false, placed: true, bounce: .985), sprite, center,
                s, 1, true, Camera);
            Assert.AreEqual(1, draws.Count);
            AssertClose(at, draws[0].Position);
            Assert.AreEqual(.1, draws[0].Angle, Tolerance);
            Assert.AreEqual(.985, draws[0].Scale, Tolerance);
            Assert.AreEqual(LooseArt.Lit, draws[0].Art);

            var glass = HtmlWindows.Get("V05");
            var lines = CutGenerator.Generate(glass, CutKind.Structure, 48).Panels[3].Lines;
            var lead = LoosePieceDraws.For(new LoosePiece(3, at, .1, false, true, placed: true, bounce: .99),
                PieceSpriteLayout.ForLines(glass, lines, 1), TablePieceShape.LeadCenter(lines),
                PieceSpriteLayout.BoardScale(glass), 1, true, Camera);
            Assert.AreEqual(.99, lead.Single().Scale, Tolerance);
        }

        [Test]
        public void For_LoosePieceWithPop_ScalesTheArtButNotTheShadowNorTheThickness()
        {
            // D04 · HTML: _desenharPeca, gwRelPeca (sombra e espessura) antes do scale(g, g); o relevo, a sobreposição,
            // o pairar, o brilho e a sujeira depois.
            var (_, piece, sprite, center, s) = Piece();
            var draws = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false, hover: 1, pulse: 1,
                bounce: .98), sprite, center, s, 1, true, Camera);
            foreach (var d in draws)
            {
                var flat = d.Sprite == LooseSprite.Shadow || d.Sprite == LooseSprite.Thickness;
                Assert.AreEqual(flat ? 1 : .98, d.Scale, Tolerance, d.Sprite.ToString());
            }
            Assert.IsTrue(draws.Any(d => d.Sprite == LooseSprite.Relief));

            var held = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false, held: true, lift: 1,
                bounce: 1.05), sprite, center, s, 1, true, Camera);
            Assert.AreEqual(1.06, held[0].Scale, Tolerance, "a sombra erguida só cresce com a subida");
            Assert.AreEqual(1.06 * 1.05, held.First(d => d.Sprite == LooseSprite.Front).Scale, Tolerance);
        }

        [Test]
        public void For_LightUp_OnlyTheLitArtAddedAtTheTargetUnturned()
        {
            // D04 · HTML: _desenharFx acende, lighter com a · (1 − r)², drawImage(cv.lit) no alvo.
            var (_, piece, sprite, center, s) = Piece();
            var at = new double2(900, 500);
            var draws = LoosePieceDraws.For(new LoosePiece(5, at, 0, false, placed: true, lightUp: .2), sprite, center,
                s, 1, false, Camera);
            Assert.AreEqual(1, draws.Count);
            Assert.AreEqual(LooseSprite.Front, draws[0].Sprite);
            Assert.AreEqual(LooseArt.Lit, draws[0].Art, "a acesa mesmo com a mesa de luz apagada");
            Assert.IsTrue(draws[0].Additive);
            Assert.AreEqual(.2, draws[0].Alpha, Tolerance);
            AssertClose(at, draws[0].Position);
            Assert.AreEqual(0, draws[0].Angle, Tolerance);

            var glass = HtmlWindows.Get("V05");
            var lines = CutGenerator.Generate(glass, CutKind.Structure, 48).Panels[3].Lines;
            var lead = LoosePieceDraws.For(new LoosePiece(3, at, 0, false, true, placed: true, lightUp: .1),
                PieceSpriteLayout.ForLines(glass, lines, 1), TablePieceShape.LeadCenter(lines),
                PieceSpriteLayout.BoardScale(glass), 1, true, Camera).Single();
            Assert.AreEqual(LooseSprite.Lead, lead.Sprite);
            Assert.IsTrue(lead.Additive);
        }

        [Test]
        public void For_DirtFade_ScalesOnlyTheDirtAlpha()
        {
            // D03 · HTML: _desenharPeca, a sujeira com globalAlpha = b · (sujaFade ?? 1).
            var (_, piece, sprite, center, s) = Piece();
            var mask = new DirtMask(Enumerable.Repeat(true, DirtMask.Side * DirtMask.Side).ToArray(), 1, DirtKind.Soot);
            var draws = LoosePieceDraws.For(new LoosePiece(5, new double2(900, 500), 0, false, dirt: mask, placed: true,
                dirtFade: .25), sprite, center, s, 1, true, Camera);
            Assert.AreEqual(1, draws[0].Alpha, Tolerance);
            Assert.AreEqual(.25, draws.Single(d => d.Sprite == LooseSprite.Dirt).Alpha, Tolerance);
        }
    }
}
