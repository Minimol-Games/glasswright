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
    /// D13 · a faixa de brilho especular que corre a 45° pela mesa (HTML: gwBrilho por peça, gwBrilhoMesa no tabuleiro),
    /// contra Tests/Golden/piece-effects.json (specular).
    /// </summary>
    public sealed class SpecularBandTests
    {
        private static IEnumerable<TestCaseData> Cases() =>
            ((JArray)Golden.File("piece-effects")["specular"]!).Select((e, i) => new TestCaseData(i));

        [TestCaseSource(nameof(Cases))]
        public void ForPiece_GoldenInput_MatchesGwBrilho(int index)
        {
            var e = Golden.File("piece-effects")["specular"]![index]!;
            var x = e["input"]!;
            var cam = (JArray)x["cam"]!;
            var band = SpecularBand.ForPiece(new SpecularBand.Camera((double)cam[0]!, (double)cam[1]!, (double)cam[2]!),
                new double2((double)x["d"]!, (double)x["m"]!), (double)x["hh"]!,
                new double4((double)x["V"]!, (double)x["v"]!, (double)x["S"]!, (double)x["z"]!),
                (int)x["W"]!, (int)x["H"]!, (double)x["b"]!, (bool)x["s"]!, (double)x["tilt"]!);

            Assert.AreEqual((bool)e["drawn"]!, band.Drawn, "desenha");
            if (!band.Drawn) return;
            Assert.AreEqual((double)e["alpha"]!, band.Alpha, 1e-12, "alfa");
            Assert.AreEqual((int)e["sprite"]![0]!, band.SpriteWidth, "largura do sprite");
            Assert.AreEqual((int)e["sprite"]![1]!, band.SpriteHeight, "altura do sprite");
            var g = ((JArray)e["gradient"]!).Select(t => (double)t).ToArray();
            Assert.AreEqual(g[0], band.Start.x, 1e-9, "início x");
            Assert.AreEqual(g[1], band.Start.y, 1e-9, "início y");
            Assert.AreEqual(g[2], band.End.x, 1e-9, "fim x");
            Assert.AreEqual(g[3], band.End.y, 1e-9, "fim y");
        }

        [Test]
        public void ForBoard_CameraAtRest_CentersTheBandsLikeGwBrilhoMesa()
        {
            // Tabuleiro 400 × 300 em (100, 50), câmera parada: centro (300, 200), P0 = 500 · 0,70711 = 353,555;
            // del = (633,555 mod 560) − 280 = −206,445; faixas em off = 206,445 + k·560, meia largura 70. Só a de
            // k = 0 fica dentro do limite (400 + 300) · 0,36 + 70 = 322 (a de k = −1 está em −353,6).
            var bands = SpecularBand.ForBoard(new SpecularBand.Camera(1, 0, 0), new double4(100, 50, 400, 300));
            Assert.AreEqual(1, bands.Count);
            var p0 = 500 * .70711;
            var off = -((p0 + 280) % 560 - 280);
            Assert.AreEqual(300 + .70711 * (off - 70), bands[0].Start.x, 1e-9);
            Assert.AreEqual(200 + .70711 * (off - 70), bands[0].Start.y, 1e-9);
            Assert.AreEqual(300 + .70711 * (off + 70), bands[0].End.x, 1e-9);
            Assert.AreEqual(200 + .70711 * (off + 70), bands[0].End.y, 1e-9);
        }

        [Test]
        public void ForBoard_Zoom_NarrowsTheBand()
        {
            // HTML: hw = 70 / z: com zoom 2 a meia largura é 35 px da mesa.
            var bands = SpecularBand.ForBoard(new SpecularBand.Camera(2, 0, 0), new double4(100, 50, 400, 300));
            Assert.IsNotEmpty(bands);
            var d = bands[0].End - bands[0].Start;
            Assert.AreEqual(35, math.length(d) / (2 * .70711 * math.SQRT2), 1e-5); // 0,70711 · √2 não é 1 exato
        }
    }
}
