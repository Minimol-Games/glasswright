using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D06 · o desenho da solda (HTML: desenhar, _gwGota, _gwPo e _gwMedidor do GWSoldaInstall, _desenharBase,
    /// _desenharFerro e _vapor) contra o golden
    /// bench-solder-art.json: a solda real do HTML dirigida por roteiros e desenhada, depois de cada passo, num contexto
    /// 2D falso que grava cada fill e stroke. Aqui os mesmos roteiros vão pela <see cref="TableSolder"/> e cada forma do
    /// <see cref="SolderArt"/> é conferida, na mesma ordem.
    /// </summary>
    public sealed class SolderArtTests
    {
        private const double Tolerance = 1e-5;

        // A matriz do golden vem arredondada a 1e-6; multiplicada por até 80 px, a forma transformada anda até ~1e-4.
        private const double TransformTolerance = 1e-3;

        private static JObject GoldenFile => Golden.File("bench-solder-art");

        public static IEnumerable<TestCaseData> Cases() =>
            ((JArray)GoldenFile["cases"]!).Select(c =>
                new TestCaseData((string)c["name"]).SetName("Draw_" + (string)c["name"] + "_MatchesHtml"));

        [TestCaseSource(nameof(Cases))]
        public void Draw(string name)
        {
            var c = (JObject)((JArray)GoldenFile["cases"]!).First(t => (string)t["name"] == name);
            var dt = (double)GoldenFile["dt"]!;
            var plan = SolderJoints.Plan(HtmlWindows.Get((string)c["window"]), (int)c["pieces"]!, (bool)c["short"]!);
            var solder = new TableSolder(plan, (string)c["mode"] == "automatica", (bool)c["click"]!,
                (bool)c["tutorial"]!, GestureTime.Normal);
            var reduced = (bool)c["reduced"]!;
            var low = (bool?)c["low"] ?? false;
            var q = (double)c["network"]!["q"]!;
            var shapes = new List<CanvasShape>();
            var points = new List<double2>();
            var labels = new List<SolderLabel>();
            var sealShown = false;
            var steps = (JArray)c["steps"]!;
            for (var i = 0; i < steps.Count; i++)
            {
                var s = (JObject)steps[i];
                switch ((string)s["op"])
                {
                    case "move":
                        solder.Move(new double2((double)s["x"]!, (double)s["y"]!));
                        break;
                    case "down":
                        solder.Press(new double2((double)s["x"]!, (double)s["y"]!));
                        break;
                    case "up":
                        solder.Release();
                        break;
                    default:
                        for (var k = 0; k < (int)s["n"]!; k++) solder.Update(dt);
                        break;
                }

                SolderArt.Draw(solder, reduced, shapes, points, labels, low);
                var draw = (JArray)s["draw"]!;
                var at = $"passo {i} ({s["op"]})";
                CheckLabels((JArray)s["labels"]!, labels, at);

                // O selo aparece uma vez, no passo em que a solda termina (HTML: gwSelo no _terminar).
                var seal = (JArray)s["seal"];
                var sealNow = !sealShown && solder.Seal != SolderSeal.None;
                sealShown |= sealNow;
                Assert.AreEqual(seal != null, sealNow, at + " selo");
                if (seal != null)
                {
                    Assert.AreEqual(1, seal.Count, at + " um selo");
                    Assert.AreEqual((string)seal[0], SealPt(solder), at + " texto do selo");
                }
                Assert.AreEqual(draw.Count, shapes.Count, at + " formas: " + string.Join(" | ", shapes.Select(x => x.ToString())));
                for (var k = 0; k < draw.Count; k++) Check((JArray)draw[k], shapes[k], points, q, $"{at} forma {k}");
            }
        }

        // O texto que o HTML escreve, em português (a Localization tem o mesmo na tabela UI).
        private static string LabelPt(SolderLabel l) => l.Kind switch
        {
            SolderLabelKind.Points => $"Pontos {l.Count} de {l.Total}",
            SolderLabelKind.Meter => l.MeterText switch
            {
                SolderMeterText.Hold => "segure",
                SolderMeterText.ReleaseNow => "solte agora",
                SolderMeterText.Passed => "passou",
                _ => "segurando…",
            },
            _ => l.ChipText switch
            {
                SolderChipText.Joints => "o ferro vai nas junções marcadas",
                SolderChipText.Hold => "segure, não é clique",
                SolderChipText.Little => "pouca solda · segure mais",
                SolderChipText.Runny => "escorreu · solte antes",
                SolderChipText.Clean => "✓ limpa",
                _ => "boa",
            },
        };

        private static string SealPt(TableSolder solder)
        {
            int n = solder.Plan.Keys.Count, clean = solder.SealCleanDrops;
            return solder.Seal switch
            {
                SolderSeal.Master => $"solda de mestre · {n} de {n} gotas limpas",
                SolderSeal.Clean => $"solda limpa · {clean} de {n} gotas limpas",
                _ => $"solda firme · {n} pontos",
            };
        }

        // Cada rótulo do HTML é a pílula preenchida, a borda e o texto, nessa ordem.
        private static void CheckLabels(JArray e, List<SolderLabel> labels, string at)
        {
            Assert.AreEqual(e.Count, labels.Count * 3, at + " rótulos");
            for (var i = 0; i < labels.Count; i++)
            {
                var l = labels[i];
                var what = $"{at} rótulo {i}";
                JArray fill = (JArray)e[i * 3], edge = (JArray)e[i * 3 + 1], text = (JArray)e[i * 3 + 2];
                Assert.AreEqual("box", (string)fill[0]);
                Assert.AreEqual("f", (string)fill[1]);
                Assert.AreEqual("s", (string)edge[1]);
                Assert.AreEqual("text", (string)text[0]);
                Assert.AreEqual((string)text[1], LabelPt(l), what + " texto");
                double x = (double)fill[2]!, y = (double)fill[3]!, w = (double)fill[4]!, h = (double)fill[5]!;
                Near(h, l.Height, what + " altura");
                Near((double)fill[6]!, l.Radius, what + " raio");
                Near((double)text[9]! + 2 * l.Padding, w, what + " margem");
                Near((double)edge[8]!, l.BorderWidth, what + " borda");
                var paint = (JArray)fill[7];
                if (l.FillBottom.Equals(l.Fill)) CheckColor(paint, l.Fill, what + " fundo");
                else
                {
                    // HTML: createLinearGradient(0, y − h/2, 0, y + h/2), do topo ao pé da pílula.
                    Assert.AreEqual("l", (string)paint[0], what + " gradiente");
                    Near((double)paint[2]!, y, what + " gradiente y0");
                    Near((double)paint[4]!, y + h, what + " gradiente y1");
                    CheckStop((JArray)paint[5], 0, l.Fill, what + " topo");
                    CheckStop((JArray)paint[6], 1, l.FillBottom, what + " pé");
                }
                foreach (var b in new[] { fill, edge }) Near((double)b[9]!, l.Alpha, what + " alfa da caixa");
                Near((double)text[8]!, l.Alpha, what + " alfa do texto");
                CheckColor((JArray)edge[7], l.Border, what + " cor da borda");
                CheckColor((JArray)text[7], l.Ink, what + " tinta");
                StringAssert.Contains($" {l.FontSize}px 'DM Sans'", (string)text[4], what + " fonte");
                if (l.Kind == SolderLabelKind.Points)
                {
                    Near(x, l.Position.x, what + " x");
                    Near(y, l.Position.y, what + " y");
                    Assert.AreEqual("left", (string)text[5]);
                    Near((double)text[2]!, x + l.Padding, what + " x do texto");
                }
                else
                {
                    Near(x + w / 2, l.CenterX(w), what + " x");
                    Near(y + h / 2, l.Position.y, what + " y");
                    Assert.AreEqual("center", (string)text[5]);
                    Near((double)text[2]!, l.CenterX(w), what + " x do texto");
                }
            }
        }

        private static void CheckStop(JArray e, double offset, ArtColor c, string what)
        {
            Near((double)e[0]!, offset, what + " posição");
            CheckColor(new JArray("c", e[1], e[2], e[3], e[4]), c, what);
        }

        private static void CheckColor(JArray e, ArtColor c, string what)
        {
            Assert.AreEqual("c", (string)e[0], what);
            Near((double)e[1]!, c.R, what + " r");
            Near((double)e[2]!, c.G, what + " g");
            Near((double)e[3]!, c.B, what + " b");
            Near((double)e[4]!, c.A, what + " a");
        }

        private static void Near(double expected, double actual, string what) =>
            Assert.AreEqual(expected, actual, Tolerance, what);

        [TestCaseSource(nameof(Cases))]
        public void Network(string name)
        {
            // HTML: _canvasJuntas, os caminhos do Path2D e cada stroke, espiados no canvas real.
            var c = (JObject)((JArray)GoldenFile["cases"]!).First(t => (string)t["name"] == name);
            var glass = HtmlWindows.Get((string)c["window"]);
            var n = (JObject)c["network"]!;
            var q = (double)n["q"]!;
            Assert.AreEqual((double)n["pad"]!, SolderNetwork.Pad, "margem");
            var size = SolderNetwork.CanvasSize(q);
            Assert.AreEqual((int)n["width"]!, size.x, "largura do canvas");
            Assert.AreEqual((int)n["height"]!, size.y, "altura do canvas");

            var strokes = (JArray)n["strokes"]!;
            Assert.AreEqual(2, strokes.Count, "dois traços");
            CheckNetworkStroke((JArray)strokes[0], SolderNetwork.GlowWidth(glass), SolderNetwork.GlowColor,
                $"blur({SolderNetwork.Blur}px)", "brilho");
            CheckNetworkStroke((JArray)strokes[1], SolderNetwork.LineWidth(glass), SolderNetwork.LineColor, "none",
                "fio");

            var paths = SolderNetwork.Paths(glass);
            var expected = (JArray)n["paths"]!;
            Assert.AreEqual(expected.Count, paths.Count, "caminhos");
            Assert.IsTrue(((JArray)n["closed"]!).All(x => (bool)x), "todos fechados");
            for (var i = 0; i < paths.Count; i++)
            {
                var e = (JArray)expected[i];
                Assert.AreEqual(e.Count, paths[i].Length, $"caminho {i} pontos");
                for (var k = 0; k < e.Count; k++)
                {
                    Near((double)e[k][0]!, paths[i][k].x, $"caminho {i} ponto {k} x");
                    Near((double)e[k][1]!, paths[i][k].y, $"caminho {i} ponto {k} y");
                }
            }
        }

        // O canvas guarda o lineWidth em float.
        private static void CheckNetworkStroke(JArray e, double width, ArtColor color, string filter, string what)
        {
            Assert.AreEqual((double)e[0]!, width, 1e-5 * math.max(1, width), what + " largura");
            var parts = ((string)e[1]!).Replace("rgba(", "").Replace(")", "").Split(',')
                .Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Near(parts[0], color.R, what + " r");
            Near(parts[1], color.G, what + " g");
            Near(parts[2], color.B, what + " b");
            Near(parts[3], color.A, what + " a");
            Assert.AreEqual(filter, (string)e[2], what + " filtro");
            Assert.AreEqual("round", (string)e[3], what + " junção");
            Assert.AreEqual("round", (string)e[4], what + " ponta");
        }

        private static void Check(JArray e, CanvasShape a, List<double2> points, double q, string at)
        {
            if ((string)e[0] == "i")
            {
                // A rede acesa: screen, no retângulo do canvas, recortada pelo círculo da luz.
                Assert.AreEqual(CanvasShapeKind.NetworkLight, a.Kind, at + " tipo");
                Assert.AreEqual(2, (int)e[1]!, at + " screen");
                Near((double)e[2]!, a.Alpha, at + " alfa");
                var img = (JArray)e[4]!;
                var rect = SolderNetwork.Rect(q);
                Near((double)img[1]!, rect.x, at + " x");
                Near((double)img[2]!, rect.y, at + " y");
                Near((double)img[3]!, rect.z, at + " w");
                Near((double)img[4]!, rect.w, at + " h");
                var clip = (JArray)((JArray)e[5]!)[0];
                Assert.AreEqual("arc", (string)clip[0]);
                Near((double)clip[1]!, a.Center.x, at + " cx");
                Near((double)clip[2]!, a.Center.y, at + " cy");
                Near((double)clip[3]!, a.Radii.x, at + " r");
                return;
            }
            Assert.AreEqual((string)e[0] == "s", a.Stroke, at + " fill/stroke");
            Assert.AreEqual((int)e[1]! == 1, a.Lighter, at + " lighter");
            Near((double)e[2]!, a.Alpha, at + " alfa");
            Near((double)e[3]!, a.Stroke ? a.LineWidth : 0, at + " largura");

            var p = (JArray)e[4]!;
            if ((string)p[0] == "c")
            {
                Assert.IsFalse(a.Paint.IsGradient, at + " cor");
                CheckColor(p, 1, a.Paint.Color, at + " cor");
            }
            else
            {
                Assert.IsTrue(a.Paint.IsGradient, at + " gradiente");
                Near((double)p[1]!, a.Paint.Center0.x, at + " x0");
                Near((double)p[2]!, a.Paint.Center0.y, at + " y0");
                Near((double)p[3]!, a.Paint.Radius0, at + " r0");
                Near((double)p[4]!, a.Paint.Center1.x, at + " x1");
                Near((double)p[5]!, a.Paint.Center1.y, at + " y1");
                Near((double)p[6]!, a.Paint.Radius1, at + " r1");
                Assert.AreEqual(p.Count - 7, a.Paint.StopCount, at + " paradas");
                for (var k = 0; k < a.Paint.StopCount; k++)
                {
                    var st = (JArray)p[7 + k];
                    var stop = a.Paint.Stop(k);
                    Near((double)st[0]!, stop.Offset, $"{at} parada {k}");
                    CheckColor(st, 1, stop.Color, $"{at} parada {k}");
                }
            }

            var path = (JArray)e[5]!;
            var seg = (JArray)path[0];
            // A transformação do canvas (translate e rotate): os pontos do golden são locais.
            var m = e.Count > 6 ? ((JArray)e[6]!).Select(x => (double)x!).ToArray() : new double[] { 1, 0, 0, 1, 0, 0 };
            double2 World(double x, double y) => new double2(m[0] * x + m[2] * y + m[4], m[1] * x + m[3] * y + m[5]);
            void NearT(double expected, double actual, string what) =>
                Assert.AreEqual(expected, actual, TransformTolerance, what);
            switch ((string)seg[0])
            {
                case "rrect":
                {
                    Assert.AreEqual(CanvasShapeKind.RoundRect, a.Kind, at + " tipo");
                    double x = (double)seg[1]!, y = (double)seg[2]!, w = (double)seg[3]!, h = (double)seg[4]!;
                    var c = World(x + w / 2, y + h / 2);
                    NearT(c.x, a.Center.x, at + " cx");
                    NearT(c.y, a.Center.y, at + " cy");
                    Near(w / 2, a.Radii.x, at + " meia largura");
                    Near(h / 2, a.Radii.y, at + " meia altura");
                    Near((double)seg[5]!, a.CornerRadius, at + " canto");
                    NearT(math.atan2(m[1], m[0]), a.Rotation, at + " rotação");
                    break;
                }
                case "move" when path.Count != 2 || (string)path[1][0] == "close":
                {
                    Assert.AreEqual(CanvasShapeKind.Path, a.Kind, at + " tipo");
                    var closed = (string)path[path.Count - 1][0] == "close";
                    Assert.AreEqual(closed, a.Closed, at + " fechada");
                    var n = path.Count - (closed ? 1 : 0);
                    Assert.AreEqual(n, a.PointCount, at + " pontos");
                    for (var k = 0; k < n; k++)
                    {
                        var pt = World((double)path[k][1]!, (double)path[k][2]!);
                        NearT(pt.x, points[a.PointStart + k].x, $"{at} ponto {k} x");
                        NearT(pt.y, points[a.PointStart + k].y, $"{at} ponto {k} y");
                    }
                    break;
                }
                case "arc":
                    Assert.AreEqual(CanvasShapeKind.Arc, a.Kind, at + " tipo");
                    Near((double)seg[1]!, a.Center.x, at + " x");
                    Near((double)seg[2]!, a.Center.y, at + " y");
                    Near((double)seg[3]!, a.Radii.x, at + " r");
                    Near((double)seg[4]!, a.Angles.x, at + " a0");
                    Near((double)seg[5]!, a.Angles.y, at + " a1");
                    break;
                case "ellipse":
                    Assert.AreEqual(CanvasShapeKind.Ellipse, a.Kind, at + " tipo");
                    Near((double)seg[1]!, a.Center.x, at + " x");
                    Near((double)seg[2]!, a.Center.y, at + " y");
                    Near((double)seg[3]!, a.Radii.x, at + " rx");
                    Near((double)seg[4]!, a.Radii.y, at + " ry");
                    Near((double)seg[5]!, a.Rotation, at + " rot");
                    Near((double)seg[6]!, a.Angles.x, at + " a0");
                    Near((double)seg[7]!, a.Angles.y, at + " a1");
                    break;
                default:
                    Assert.AreEqual(CanvasShapeKind.Line, a.Kind, at + " tipo");
                    var to = (JArray)path[1];
                    Near((double)seg[1]!, a.Center.x, at + " x0");
                    Near((double)seg[2]!, a.Center.y, at + " y0");
                    Near((double)to[1]!, a.End.x, at + " x1");
                    Near((double)to[2]!, a.End.y, at + " y1");
                    break;
            }
        }

        private static void CheckColor(JArray e, int i, ArtColor c, string at)
        {
            Near((double)e[i]!, c.R, at + " r");
            Near((double)e[i + 1]!, c.G, at + " g");
            Near((double)e[i + 2]!, c.B, at + " b");
            Near((double)e[i + 3]!, c.A, at + " a");
        }
    }
}
