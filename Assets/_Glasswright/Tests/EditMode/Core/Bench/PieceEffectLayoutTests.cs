using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · tamanho e margem do canvas de cada efeito da peça (HTML: ct, gwSombraC, gwSilueta, lt, Hc) e o lugar
    /// dele na folha, contra Tests/Golden/piece-effects.json.
    /// </summary>
    public sealed class PieceEffectLayoutTests
    {
        private static JObject GoldenFile => Golden.File("piece-effects");

        /// <summary>Nome do efeito no golden.</summary>
        public static readonly IReadOnlyDictionary<string, PieceEffect> Effects = new Dictionary<string, PieceEffect>
        {
            ["lift"] = PieceEffect.LiftShadow,
            ["loose"] = PieceEffect.LooseShadow,
            ["thickness"] = PieceEffect.Thickness,
            ["glow"] = PieceEffect.Glow,
            ["relief"] = PieceEffect.Relief,
        };

        private static IEnumerable<TestCaseData> CasesAndEffects() =>
            ((JObject)GoldenFile["cases"]!).Properties().SelectMany(c => Effects.Keys.Select(e => new TestCaseData(c.Name, e)));

        [TestCaseSource(nameof(CasesAndEffects))]
        public void For_EverySprite_MatchesTheHtmlCanvas(string name, string effect)
        {
            var c = (JObject)GoldenFile["cases"]![name]!;
            var q = (double)GoldenFile["quality"]!;
            var pieces = (JArray)c["pieces"]!;
            var sprites = (JArray)c["effects"]![effect]!["sprites"]!;
            Assert.AreEqual(pieces.Count, sprites.Count);
            for (var i = 0; i < pieces.Count; i++)
            {
                var l = PieceEffectLayout.For(Effects[effect], (int)pieces[i]["W"]!, (int)pieces[i]["H"]!, q,
                    (double)pieces[i]["a"]!);
                var where = $"{name} {effect} peça {i}";
                Assert.AreEqual((int)sprites[i]["w"]!, l.Width, where);
                Assert.AreEqual((int)sprites[i]["h"]!, l.Height, where);
                Assert.AreEqual((int)sprites[i]["margin"]!, l.Margin, where);
            }
        }

        [TestCaseSource(nameof(CasesAndEffects))]
        public void Pack_EffectSprites_MatchesTheSheetSlots(string name, string effect)
        {
            var sheet = (JObject)GoldenFile["sheet"]!;
            var e = (JObject)GoldenFile["cases"]![name]!["effects"]![effect]!;
            var sprites = (JArray)e["sprites"]!;
            var packed = PieceSpriteSheet.Pack(sprites.Select(s => new int2((int)s["w"]!, (int)s["h"]!)).ToList(),
                (int)sheet["width"]!, (int)sheet["gap"]!);
            Assert.AreEqual((int)e["width"]!, packed.Size.x, "largura da folha");
            Assert.AreEqual((int)e["height"]!, packed.Size.y, "altura da folha");
            for (var i = 0; i < sprites.Count; i++)
                Assert.AreEqual(new int2((int)sprites[i]["slot"]![0]!, (int)sprites[i]["slot"]![1]!), packed.Slots[i], $"peça {i}");
        }

        [Test]
        public void ReliefScale_GoldenPieces_IsSpriteWidthOverBoardWidth()
        {
            // HTML: Hc(l, l.width / S), S = largura da caixa na mesa (bb.w · s).
            var c = (JObject)GoldenFile["cases"]!["V04-classico-108"]!;
            var glass = HtmlWindows.Get("V04");
            var sprites = (JArray)Golden.File("piece-sprites")["cases"]!["V04-classico-108"]!["pieces"]!;
            var pieces = (JArray)c["pieces"]!;
            for (var i = 0; i < pieces.Count; i++)
            {
                var l = PieceSpriteLayout.For(glass, PieceSpriteLayoutTests.PieceFrom(sprites[i]), (double)GoldenFile["quality"]!);
                Assert.AreEqual((double)pieces[i]["a"]!, PieceEffectLayout.ReliefScale(l, (double)c["scale"]!), 1e-12, $"peça {i}");
            }
        }

        [Test]
        public void For_QualityPointSix_DrawsAndBlursLikeTheHtml()
        {
            // HTML: ct blur(round(6q)), gwSombraC blur(max(1, round(4,5q·0,5))) com o sprite em mg·0,5 e metade do
            // tamanho, gwSilueta na metade arredondada, lt blur(round(9q·0,5)) em o·0,5, Hc com o fio de luz
            // deslocado max(1, round(1,2a)).
            var lift = PieceEffectLayout.For(PieceEffect.LiftShadow, 41, 33, .6, .6);
            Assert.AreEqual(4, lift.Blur);
            Assert.AreEqual(new double4(6, 6, 41, 33), lift.Draw);

            var loose = PieceEffectLayout.For(PieceEffect.LooseShadow, 41, 33, .6, .6);
            Assert.AreEqual(1, loose.Blur);
            Assert.AreEqual(new double4(4, 4, 20.5, 16.5), loose.Draw);
            Assert.AreEqual(29, loose.Width); // round((41 + 16) · 0,5)

            var thickness = PieceEffectLayout.For(PieceEffect.Thickness, 41, 33, .6, .6);
            Assert.AreEqual(0, thickness.Blur);
            Assert.AreEqual(new double4(0, 0, 21, 17), thickness.Draw);

            var glow = PieceEffectLayout.For(PieceEffect.Glow, 41, 33, .6, .6);
            Assert.AreEqual(3, glow.Blur);
            Assert.AreEqual(new double4(8, 8, 20.5, 16.5), glow.Draw);
            Assert.AreEqual(37, glow.Width); // (41 + 32) · 0,5 = 36,5, para cima (z2)

            var relief = PieceEffectLayout.For(PieceEffect.Relief, 41, 33, .6, .62);
            Assert.AreEqual(0, relief.Blur);
            Assert.AreEqual(1, relief.RimShift);
            Assert.AreEqual(new double4(4, 4, 41, 33), relief.Draw);
            Assert.AreEqual(2, PieceEffectLayout.For(PieceEffect.Relief, 41, 33, 1.3, 1.3).RimShift);
        }
    }
}
