using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D13 · a câmera da mesa (HTML: C7.cam, zoomEm, deslocar, _limitarCam, ftq_limitarCam, focarTabuleiro,
    /// centralizar, focarTapete, atualizar, qualidadeDesejada) contra Tests/Golden/bench-camera.json: cada cenário é
    /// refeito passo a passo e a câmera inteira é conferida depois de cada passo.
    /// </summary>
    public sealed class TableCameraTests
    {
        private const double Tolerance = 1e-9;

        private static JObject GoldenFile => Golden.File("bench-camera");

        private static IEnumerable<string> Scenarios() =>
            ((JArray)GoldenFile["scenarios"]!).Select(s => (string)s["name"]!);

        [TestCaseSource(nameof(Scenarios))]
        public void Steps_GoldenScenario_MatchTheHtmlCamera(string name)
        {
            var sc = ((JArray)GoldenFile["scenarios"]!).First(s => (string)s["name"]! == name);
            var start = sc["start"]!;
            var camera = new TableCamera
            {
                HomeZoom = (double)start["zCasa"]!,
                BigTableZoom = start["grande"] == null ? null : (double?)start["grande"],
                ReferenceWindowOpen = (bool?)start["refJanela"] ?? false,
                Tilted = (bool?)start["tilt"] ?? false,
            };
            var reduced = false;
            var i = 0;
            foreach (var step in (JArray)sc["steps"]!)
            {
                var op = (string)step["op"]!;
                var args = (JArray)step["args"]!;
                var where = $"{name} passo {i++} ({op})";
                switch (op)
                {
                    case "zoom":
                        camera.ZoomAt(new double2((double)args[0]!, (double)args[1]!), (double)args[2]!);
                        break;
                    case "pan":
                        camera.Pan(new double2((double)args[0]!, (double)args[1]!));
                        break;
                    case "frame":
                        camera.Update((double)args[0]!, reduced);
                        break;
                    case "reduced":
                        reduced = (bool)args[0]!;
                        break;
                    case "board":
                        camera.FocusBoard((bool)args[0]!);
                        break;
                    case "center":
                        camera.Center((bool)args[0]!);
                        break;
                    case "rug":
                        var r = args[0]!;
                        camera.FocusRect(new double4((double)r["x"]!, (double)r["y"]!, (double)r["w"]!, (double)r["h"]!));
                        break;
                    case "probe":
                        var p = new double2((double)args[0]!, (double)args[1]!);
                        var w = camera.ScreenToWorld(p);
                        var s = camera.WorldToScreen(w);
                        Assert.AreEqual((double)step["world"]![0]!, w.x, Tolerance, where + " mundo x");
                        Assert.AreEqual((double)step["world"]![1]!, w.y, Tolerance, where + " mundo y");
                        Assert.AreEqual((double)step["screen"]![0]!, s.x, Tolerance, where + " tela x");
                        Assert.AreEqual((double)step["screen"]![1]!, s.y, Tolerance, where + " tela y");
                        break;
                    default:
                        Assert.Fail("operação desconhecida: " + op);
                        break;
                }
                var cam = step["cam"]!;
                Assert.AreEqual((double)cam["z"]!, camera.Zoom, Tolerance, where + " z");
                Assert.AreEqual((double)cam["tx"]!, camera.X, Tolerance, where + " tx");
                Assert.AreEqual((double)cam["ty"]!, camera.Y, Tolerance, where + " ty");
                Assert.AreEqual((double)cam["zAlvo"]!, camera.TargetZoom, Tolerance, where + " zAlvo");
                Assert.AreEqual((double)cam["txA"]!, camera.TargetX, Tolerance, where + " txA");
                Assert.AreEqual((double)cam["tyA"]!, camera.TargetY, Tolerance, where + " tyA");
            }
        }

        [Test]
        public void Quality_GoldenZooms_MatchQualidadeDesejada()
        {
            foreach (var q in (JArray)GoldenFile["quality"]!)
                Assert.AreEqual((double)q["q"]!, TableCamera.Quality((double)q["z"]!, (double)q["zAlvo"]!,
                    (double)q["pxr"]!, (double)q["teto"]!), Tolerance, q.ToString(Newtonsoft.Json.Formatting.None));
        }

        [Test]
        public void Tilt_GoldenPoints_MatchGwTilt()
        {
            var p = GoldenFile["tiltParams"]!;
            Assert.AreEqual((double)p["angle"]!, TableTilt.AngleDegrees);
            Assert.AreEqual((double)p["scale"]!, TableTilt.Scale);
            Assert.AreEqual((double)p["perspective"]!, TableTilt.Perspective);
            foreach (var t in (JArray)GoldenFile["tilt"]!)
            {
                var pt = new double2((double)t["x"]!, (double)t["y"]!);
                var f = TableTilt.Forward(pt);
                var inv = TableTilt.Inverse(pt);
                Assert.AreEqual((double)t["fwd"]![0]!, f.x, Tolerance, $"fwd x {pt}");
                Assert.AreEqual((double)t["fwd"]![1]!, f.y, Tolerance, $"fwd y {pt}");
                Assert.AreEqual((double)t["inv"]![0]!, inv.x, Tolerance, $"inv x {pt}");
                Assert.AreEqual((double)t["inv"]![1]!, inv.y, Tolerance, $"inv y {pt}");
            }
        }

        [Test]
        public void Tilt_InverseOfForward_IsThePoint()
        {
            var p = new double2(321, 789);
            var back = TableTilt.Inverse(TableTilt.Forward(p));
            Assert.AreEqual(p.x, back.x, 1e-9);
            Assert.AreEqual(p.y, back.y, 1e-9);
        }

        [Test]
        public void Board_IsTheHtmlRect()
        {
            var b = ((JArray)GoldenFile["board"]!).Select(t => (double)t).ToArray();
            Assert.AreEqual(new double4(b[0], b[1], b[2], b[3]), TableLayout.Board);
        }

        [Test]
        public void WheelFactor_Notches_FollowTheHtml()
        {
            // HTML: Math.pow(ctrlKey ? 1.012 : 1.0015, −deltaY · (inverter_roda ? −1 : 1)).
            Assert.AreEqual(math.pow(1.0015, 120), TableCamera.WheelFactor(-120, false, false), 1e-12);
            Assert.AreEqual(math.pow(1.012, -10), TableCamera.WheelFactor(10, true, false), 1e-12);
            Assert.AreEqual(math.pow(1.0015, -120), TableCamera.WheelFactor(-120, false, true), 1e-12);
            Assert.AreEqual(1.15, TableCamera.KeyZoomStep);
        }

        [Test]
        public void Restore_SavedCamera_SetsCameraAndTargetWithoutLimits()
        {
            // HTML: _restaurar põe z, tx e ty na câmera e no alvo, sem passar pelos limites.
            var camera = new TableCamera();
            camera.Restore(2.1, -1350.5, -610.25);
            Assert.AreEqual(2.1, camera.Zoom);
            Assert.AreEqual(-1350.5, camera.X);
            Assert.AreEqual(-610.25, camera.Y);
            Assert.AreEqual(2.1, camera.TargetZoom);
            Assert.AreEqual(-1350.5, camera.TargetX);
            Assert.AreEqual(-610.25, camera.TargetY);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FocusWindow_FramesTheBoardBigAndCentered(bool immediate)
        {
            // D05 · HTML: gw103_janela, z = min(2,5, 1080·,86 / J.h), tx = 960 − (J.x + J.w/2)·z, ty = 540 − (J.y + J.h/2)·z,
            // direto no alvo (sem os limites); no movimento reduzido, na câmera também.
            var camera = new TableCamera();
            camera.FocusWindow(immediate);
            var z = math.min(2.5, 1080 * .86 / 800);
            Assert.AreEqual(z, camera.TargetZoom, 1e-12);
            Assert.AreEqual(960 - (560 + 400) * z, camera.TargetX, 1e-9);
            Assert.AreEqual(540 - (140 + 400) * z, camera.TargetY, 1e-9);
            Assert.AreEqual(immediate ? z : 1, camera.Zoom, 1e-12);
        }

        [Test]
        public void MinZoom_BigTable_GoesBelowPointSix()
        {
            Assert.AreEqual(.6, new TableCamera().MinZoom);
            Assert.AreEqual(.45, new TableCamera { BigTableZoom = .45 }.MinZoom);
            Assert.AreEqual(.6, new TableCamera { BigTableZoom = .8 }.MinZoom);
        }
    }
}
