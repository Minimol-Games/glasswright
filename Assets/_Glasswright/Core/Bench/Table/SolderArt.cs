using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · o desenho da solda sobre a mesa, como formas de canvas na ordem do HTML (desenhar do GWSoldaInstall): o pó
    /// em volta das gotas (_gwPo), as marcas das juntas abertas com o pulso da mais perto, as gotas que assentam quentes
    /// e esfriam (_gwGota), a gota que cresce com o ferro seguro e escorre, as que falharam e caem, as do resto, a base
    /// com a mola (_desenharBase), o ferro (_desenharFerro) e o vapor (_vapor), o brilho da ponta do ferro, o medidor da
    /// volta com a faixa dourada (_gwMedidor), a rede acesa pela luz (_canvasJuntas, ver <see cref="SolderNetwork"/>) e o
    /// anel da luz que corre a rede. Ficam de fora a fumaça, os chips e os rótulos com texto (o "Pontos k de n" e o do
    /// medidor).
    /// </summary>
    public static class SolderArt
    {
        // HTML: GWSoldaInstall, TAU = 6,2832 (não 2π).
        private const double Tau = 6.2832;

        // HTML: arc(…, 0, 7), o círculo inteiro.
        private const double Full = 7;

        private static readonly ArtColor Mark = ArtColor.Rgba(255, 210, 90, 1); // #ffd25a
        private static readonly ArtColor MarkLit = ArtColor.Rgba(255, 240, 176, 1); // #fff0b0
        private static readonly ArtColor MarkEdge = ArtColor.Rgba(36, 18, 6, .92);
        private static readonly ArtColor Dark = ArtColor.Rgba(26, 15, 8, .92);

        /// <summary>
        /// Põe em <paramref name="into"/> (esvaziada antes) as formas da solda neste quadro, e em
        /// <paramref name="points"/> (também esvaziada) os pontos das linhas quebradas. Com
        /// <paramref name="reducedMotion"/>, sem o pulso da junta mais perto, sem o estalo da gota, sem o vapor e com o
        /// brilho do ferro parado (HTML: R.movReduzido). Em <paramref name="labels"/> (esvaziada antes, quando vem), os
        /// rótulos de texto: a contagem das chaves e a dica do medidor. Com <paramref name="lowPower"/>, sem o vapor, sem
        /// o calor em volta da gota nova, sem o brilho da faixa certa e com menos pó (HTML: R.baixoConsumo).
        /// </summary>
        public static void Draw(TableSolder solder, bool reducedMotion, List<CanvasShape> into, List<double2> points,
            List<SolderLabel> labels = null, bool lowPower = false)
        {
            into.Clear();
            points.Clear();
            labels?.Clear();
            var plan = solder.Plan;
            var keys = plan.Keys;
            var rest = plan.Rest;
            var state = solder.State;
            var end = state == SolderState.Light || state == SolderState.End;
            var al = end ? 1 - math.saturate((solder.ReturnTime ?? 0) / .6) : 1;
            var r = plan.Radius;
            var manual = !solder.Automatic && state != SolderState.Auto && !solder.ClickGestures;

            // O pó em volta das gotas, que some no fim.
            var kp = state == SolderState.End ? math.max(0, 1 - (solder.EndTime ?? 0) / .9) : 1;
            if (kp > 0)
            {
                foreach (var j in keys)
                    if (j.Seated)
                        Dust(into, j, kp, lowPower);
                foreach (var j in rest)
                    if (j.Seated)
                        Dust(into, j, kp, lowPower);
            }

            SolderJoint meterJoint = null;
            double meterFraction = 0;
            var meterHeld = false;
            if (al > 0)
            {
                // A junta aberta mais perto do ponteiro (ou do ferro em descanso) pulsa; no tutorial, sem ponteiro, a
                // primeira aberta.
                SolderJoint near = null;
                var tutorial = solder.TutorialActive;
                if (!end && state == SolderState.Waiting)
                {
                    var bd = 1e9;
                    var from = solder.Pointer ?? TableSolder.IronHome;
                    foreach (var j in keys)
                    {
                        if (j.Seated) continue;
                        if (tutorial && solder.Pointer == null)
                        {
                            near = j;
                            break;
                        }
                        var d = SolderJoints.JsHypot(j.Position.x - from.x, j.Position.y - from.y);
                        if (d < bd)
                        {
                            bd = d;
                            near = j;
                        }
                    }
                }

                var held = solder.Held;
                foreach (var j in keys)
                {
                    if (j.Seated)
                    {
                        Drop(into, j.Position, j.Age, j.Grade == SolderGrade.Good ? DropKind.Good : DropKind.Clean, r,
                            al, reducedMotion, lowPower);
                        continue;
                    }
                    if (end) continue;
                    var sel = held == j;
                    var hov = held == null && solder.Hover == j;
                    var pn = j == near && !sel && !hov && held == null;
                    var dim = (tutorial && !sel && !hov && !pn ? .6 : 1) * (held != null && !sel ? .6 : 1);
                    var rad = sel || hov ? r + 3 : r + 6 + (pn ? 2 : 0);
                    var p = j.Position;
                    if (pn && !reducedMotion)
                    {
                        var ph = solder.Time * 1.1 % 1;
                        into.Add(CanvasShape.Arc(p, r * 3.2, 0, Full, CanvasPaint.Radial(p, r * .4, p, r * 3.2,
                                new ArtColorStop(0, ArtColor.Rgba(255, 200, 90, .75)),
                                new ArtColorStop(1, ArtColor.Rgba(255, 160, 50, 0))), .55 * al, lighter: true));
                        into.Add(CanvasShape.Arc(p, rad + 4 + ph * r * 2.2, 0, Full, CanvasPaint.Solid(Mark),
                            (1 - ph) * .95 * al, 3));
                    }
                    var lw = sel || hov || pn ? 3.4 : 2.6;
                    into.Add(CanvasShape.Arc(p, rad, 0, Full, CanvasPaint.Solid(MarkEdge), al * dim, lw + 3));
                    into.Add(CanvasShape.Arc(p, rad, 0, Full, CanvasPaint.Solid(sel || hov ? MarkLit : Mark), al * dim,
                        lw));
                    into.Add(CanvasShape.Arc(p, 2.2, 0, Full, CanvasPaint.Solid(pn ? MarkLit : Mark), al * dim));
                    if (sel || hov && manual) meterJoint = j;
                }

                if (meterJoint != null && !end)
                {
                    var j = meterJoint;
                    meterHeld = held == j;
                    meterFraction = meterHeld ? solder.HeldTime / solder.Duration(j) : 0;
                    var w = solder.Band(j);
                    if (meterHeld) GrowingDrop(into, j.Position, meterFraction, w, r);
                }
                else meterJoint = null;

                // A contagem das chaves fechadas, enquanto espera o ferro (HTML: "Pontos k de n").
                if (labels != null && !end && state == SolderState.Waiting)
                {
                    var seated = 0;
                    foreach (var j in keys)
                        if (j.Seated)
                            seated++;
                    labels.Add(SolderLabel.Points(seated, keys.Count));
                }

                // As gotas que falharam caem (a gorda, ao dobro).
                foreach (var f in solder.Failures)
                {
                    var k0 = 1 - f.Age / .4;
                    var at = f.Position + new double2(0, f.Age * 14 * (f.Runny ? 2 : 1));
                    Drop(into, at, f.Age + .6, f.Runny ? DropKind.Fat : DropKind.Cold, r, k0 * al, reducedMotion, lowPower);
                }

                foreach (var j in rest)
                {
                    if (!j.Seated || end && al <= 0) continue;
                    Drop(into, j.Position, j.Age, DropKind.Clean, r * .8, al, reducedMotion, lowPower);
                }
            }

            Base(into, points);
            Iron(into, points, solder.Iron, solder.Target != null ? -.55 : -.7);
            if (!reducedMotion && !lowPower) Steam(into, solder.Iron, solder.Time);

            // O brilho da ponta do ferro: seguro, pulsando; sobre uma junta, parado.
            var hover = solder.Hover != null && solder.Held == null && state == SolderState.Waiting;
            var glow = solder.Held != null ? reducedMotion ? .6 : .6 + .4 * math.sin(solder.Time * 22) : hover ? .45 : 0;
            if (glow > 0)
            {
                var rot = solder.Target != null ? -.55 : -.7;
                var tip = solder.Iron - 6 * new double2(math.cos(rot), math.sin(rot));
                into.Add(CanvasShape.Arc(tip, 20, 0, Full, CanvasPaint.Radial(tip, 0, tip, 20,
                    new ArtColorStop(0, ArtColor.Rgba(255, 190, 90, JsToFixed(.95 * glow, 3))),
                    new ArtColorStop(.4, ArtColor.Rgba(255, 120, 40, .45)),
                    new ArtColorStop(1, ArtColor.Rgba(255, 120, 40, 0))), 1, lighter: true));
            }

            if (!end && al > 0 && meterJoint != null)
                Meter(into, labels, meterJoint.Position, meterFraction, meterHeld, solder.Band(meterJoint), r, lowPower);

            // Os chips das notas e dos avisos, até a luz (HTML: _gwChips).
            if (!end && labels != null)
            {
                var chips = solder.Chips;
                for (var i = 0; i < chips.Count; i++) labels.Add(SolderLabel.Chip(chips[i]));
            }

            if (end)
            {
                // A rede acesa (SolderNetwork) dentro do círculo da luz, que cresce da última chave; no fim, cheia e
                // sumindo em 1,2 s.
                var bb = state == SolderState.End ? 1 : GlassBox.Ease(solder.Light);
                var c = solder.LightCenter ?? TableLayout.Board.xy + TableLayout.Board.zw / 2;
                var alpha = state == SolderState.End
                    ? math.max(0, .35 * (1 - (solder.EndTime ?? 0) / 1.2))
                    : .62 - .27 * bb;
                into.Add(CanvasShape.NetworkLight(c, math.max(1, 1300 * bb), alpha));
            }

            // O anel da luz que corre a rede a partir da última chave.
            if (state == SolderState.Light)
            {
                var bb = GlassBox.Ease(solder.Light);
                var c = solder.LightCenter ?? TableLayout.Board.xy + TableLayout.Board.zw / 2;
                into.Add(CanvasShape.Arc(c, 1300 * bb, 0, Full, CanvasPaint.Solid(ArtColor.Rgba(255, 240, 200, .5)),
                    1 - bb, 3, true));
            }
        }

        // HTML: _desenharBase, a sombra, o bloco de madeira e a mola do descanso do ferro.
        private static void Base(List<CanvasShape> into, List<double2> points)
        {
            var o = TableSolder.IronHome.x;
            var t = TableSolder.IronHome.y;
            into.Add(CanvasShape.Ellipse(new double2(o + 4, t + 46), new double2(46, 12), 0, 0, Full,
                CanvasPaint.Solid(ArtColor.Rgba(0, 0, 0, .35)), 1));
            var center = new double2(o - 42 + 42, t + 30 + 8);
            into.Add(CanvasShape.RoundRect(center, new double2(42, 8), 6, 0,
                CanvasPaint.Solid(ArtColor.Rgba(107, 74, 52, 1)), 1)); // #6B4A34
            into.Add(CanvasShape.RoundRect(center, new double2(42, 8), 6, 0,
                CanvasPaint.Solid(ArtColor.Rgba(42, 28, 20, 1)), 1, 2.5)); // #2A1C14
            var start = points.Count;
            for (var r = 0; r <= 40; r++)
            {
                var s = r / 40.0;
                var i = s * math.PI_DBL * 9;
                var n = 12 - 4 * s;
                points.Add(new double2(o - 20 + s * 34 + math.cos(i) * 3, t + 26 - s * 30 + math.sin(i) * n * .35));
            }
            into.Add(CanvasShape.Path(start, 41, false, CanvasPaint.Solid(ArtColor.Rgba(142, 140, 150, 1)), 1, 3));
        }

        // HTML: _desenharFerro, o cabo de madeira e a ponta de metal, girados em volta da ponta.
        private static void Iron(List<CanvasShape> into, List<double2> points, double2 at, double rotation)
        {
            var c = math.cos(rotation);
            var s = math.sin(rotation);
            double2 World(double x, double y) => at + new double2(c * x - s * y, s * x + c * y);
            var edge = CanvasPaint.Solid(ArtColor.Rgba(30, 22, 18, 1)); // #1E1612
            var center = World(45, 0);
            into.Add(CanvasShape.RoundRect(center, new double2(35, 7), 6, rotation,
                CanvasPaint.Solid(ArtColor.Rgba(91, 70, 54, 1)), 1)); // #5B4636
            into.Add(CanvasShape.RoundRect(center, new double2(35, 7), 6, rotation, edge, 1, 2.5));
            var start = points.Count;
            points.Add(World(10, -4));
            points.Add(World(-6, 0));
            points.Add(World(10, 4));
            into.Add(CanvasShape.Path(start, 3, true, CanvasPaint.Solid(ArtColor.Rgba(154, 152, 162, 1)), 1)); // #9A98A2
            into.Add(CanvasShape.Path(start, 3, true, edge, 1, 2.5));
        }

        // HTML: _vapor, cinco bolhas que sobem da ponta e somem; nascem com o ferro (t·2).
        private static void Steam(List<CanvasShape> into, double2 at, double time)
        {
            for (var r = 0; r < 5; r++)
            {
                var s = (time * .7 + r / 5.0) % 1;
                var a = (1 - s) * .22 * math.min(1, time * 2);
                into.Add(CanvasShape.Arc(new double2(at.x - 4 + math.sin(s * 7 + r) * 6, at.y - 10 - s * 46), 4 + s * 9,
                    0, Full, CanvasPaint.Solid(ArtColor.Rgba(250, 246, 240, a)), 1));
            }
        }

        private enum DropKind
        {
            Clean,
            Good,
            Cold,
            Fat,
        }

        // HTML: _gwGota, a gota quente (laranja) que esfria até a prata pela idade.
        private static void Drop(List<CanvasShape> into, double2 p, double age, DropKind kind, double r, double k0,
            bool reducedMotion, bool lowPower)
        {
            var k = math.saturate(age / .6);
            bool cold = kind == DropKind.Cold, fat = kind == DropKind.Fat, good = kind == DropKind.Good;
            var pop = reducedMotion ? 1 : .82 + .18 * OutCubic(math.saturate(age / .14));
            var rr = r * (cold ? .62 : fat ? 1.2 : good ? .84 : .92) * pop;
            if (k < 1 && !lowPower)
                into.Add(CanvasShape.Arc(p, rr * 3, 0, Full, CanvasPaint.Radial(p, 0, p, rr * 3,
                        new ArtColorStop(0, ArtColor.Rgba(255, 206, 120, .9)),
                        new ArtColorStop(1, ArtColor.Rgba(255, 140, 40, 0))), (1 - k) * .7 * k0));
            if (fat)
                into.Add(CanvasShape.Ellipse(p + new double2(0, rr * .55 + 3), new double2(rr * .5, rr * .5 + 6), 0, 0,
                    Full, CanvasPaint.Solid(ArtColor.Rgba(120, 124, 132, .55 * k0)), k0));

            var hot = new double3(255, 243, 208);
            var coldC = cold ? new double3(168, 170, 174) : good ? new double3(204, 208, 214) : new double3(222, 226, 232);
            var edge0 = new double3(255, 140, 50);
            var edge1 = cold ? new double3(96, 98, 104) : new double3(120, 124, 134);
            var c0 = math.floor(hot + (coldC - hot) * k + .5);
            var c1 = math.floor(edge0 + (edge1 - edge0) * k + .5);
            var paint = CanvasPaint.Radial(p - rr * new double2(.35, .4), rr * .1, p, rr,
                new ArtColorStop(0, ArtColor.Rgba(c0.x, c0.y, c0.z, 1)),
                new ArtColorStop(1, ArtColor.Rgba(c1.x, c1.y, c1.z, 1)));
            var edge = CanvasPaint.Solid(ArtColor.Rgba(30, 26, 34, .5));
            if (good)
            {
                var radii = new double2(rr * 1.12, rr * .9);
                into.Add(CanvasShape.Ellipse(p, radii, .5, 0, Full, paint, k0));
                into.Add(CanvasShape.Ellipse(p, radii, .5, 0, Full, edge, k0, 1));
            }
            else
            {
                into.Add(CanvasShape.Arc(p, rr, 0, Full, paint, k0));
                into.Add(CanvasShape.Arc(p, rr, 0, Full, edge, k0, 1));
            }
            if (!cold)
                into.Add(CanvasShape.Arc(p - rr * new double2(.34, .38), rr * (good ? .18 : .26), 0, Full,
                    CanvasPaint.Solid(ArtColor.Rgba(255, 255, 255, JsToFixed((good ? .2 : .35) + .5 * k, 2))), k0));
        }

        // HTML: desenhar, a gota que cresce com o medidor e, passada a faixa, começa a escorrer.
        private static void GrowingDrop(List<CanvasShape> into, double2 p, double fr, double2 w, double r)
        {
            var kf = math.saturate(fr / w.y);
            var rd = r * (.2 + .75 * kf) * (fr > w.y ? 1 + (fr - w.y) * 2.2 : 1);
            var late = fr > w.y + .09;
            var radius = math.max(2, rd);
            into.Add(CanvasShape.Arc(p, radius, 0, Full, CanvasPaint.Radial(p - rd * .3, 0, p, radius,
                new ArtColorStop(0, late ? ArtColor.Rgba(255, 255, 255, 1) : ArtColor.Rgba(255, 243, 208, 1)),
                new ArtColorStop(1, late ? ArtColor.Rgba(255, 122, 58, 1) : ArtColor.Rgba(255, 140, 50, 1))), 1));
            if (fr > w.y)
                into.Add(CanvasShape.Ellipse(p + new double2(0, rd * .7 + (fr - w.y) * 30),
                    new double2(rd * .4, rd * .4 + (fr - w.y) * 26), 0, 0, Full,
                    CanvasPaint.Solid(ArtColor.Rgba(255, 140, 60, .85)), 1));
        }

        // HTML: _gwPo, o pó que a gota deixa em volta (a fase de polir o tira); mais nas chaves com erro.
        private static void Dust(List<CanvasShape> into, SolderJoint j, double k0, bool lowPower)
        {
            if (j.Age < .2 || k0 <= 0 || lowPower && !j.IsKey) return;
            var kk = math.saturate((j.Age - .2) / 1.1) * k0;
            var dirt = math.min(3, j.Dirt);
            var r = j.IsKey ? 62 + 15 * dirt : 42;
            var am = (j.IsKey ? .55 + .08 * dirt : .36) * kk;
            var p = j.Position;
            into.Add(CanvasShape.Arc(p, r, 0, Full, CanvasPaint.Radial(p, r * .15, p, r,
                new ArtColorStop(0, ArtColor.Rgba(234, 229, 219, JsToFixed(am, 3))),
                new ArtColorStop(.55, ArtColor.Rgba(232, 226, 214, JsToFixed(am * .55, 3))),
                new ArtColorStop(1, ArtColor.Rgba(232, 226, 214, 0))), 1));
            if (!j.IsKey || lowPower) return;
            var grain = CanvasPaint.Solid(ArtColor.Rgba(244, 240, 230, JsToFixed(.5 * kk, 3)));
            var s0 = (p.x * 13.7 + p.y * 7.3) % 6.28;
            for (var i = 0; i < 9; i++)
            {
                var an = s0 + i * 2.4;
                var d = r * (.35 + .6 * (i * 37 % 10 / 10.0));
                into.Add(CanvasShape.Arc(p + new double2(math.cos(an) * d, math.sin(an) * d * .9), 1.1 + i % 3 * .5, 0,
                    Full, grain, 1));
            }
        }

        // HTML: _gwMedidor, o anel da volta com a faixa dourada, as marcas da faixa e, com o ferro seguro, o ponteiro.
        private static void Meter(List<CanvasShape> into, List<SolderLabel> labels, double2 p, double fr, bool active,
            double2 w, double r, bool lowPower)
        {
            var g = math.max(r + 28, 44);
            const double mg = SolderMeter.Margin;
            var inside = active && fr >= w.x && fr <= w.y;
            var past = active && fr > w.y;
            if (labels != null)
            {
                // A dica abaixo da junta, ou acima quando passaria de 70 px sob o tabuleiro.
                var board = TableLayout.Board;
                var ty = p.y + g + 30 > board.y + board.w + 70 ? p.y - g - 30 : p.y + g + 30;
                labels.Add(SolderLabel.Meter(new double2(p.x, ty), !active ? SolderMeterText.Hold
                    : inside ? SolderMeterText.ReleaseNow
                    : past ? SolderMeterText.Passed
                    : SolderMeterText.Holding));
            }
            var alpha = active ? 1 : .8;
            if (inside && !lowPower)
                into.Add(CanvasShape.Arc(p, g * 1.7, 0, Full, CanvasPaint.Radial(p, g * .5, p, g * 1.7,
                    new ArtColorStop(0, ArtColor.Rgba(255, 226, 122, .55)),
                    new ArtColorStop(1, ArtColor.Rgba(255, 200, 90, 0))), alpha, lighter: true));
            Ring(into, p, g, 0, 1, 19, Dark, alpha);
            Ring(into, p, g, 0, 1, 13, ArtColor.Rgba(255, 244, 214, .2), alpha);
            Ring(into, p, g, w.x - mg, w.y + mg, 13, ArtColor.Rgba(233, 185, 63, .42), alpha);
            Ring(into, p, g, w.x, w.y, inside ? 15 : 13,
                inside ? ArtColor.Rgba(255, 226, 122, 1) : ArtColor.Rgba(233, 185, 63, 1), alpha);
            var tick = CanvasPaint.Solid(ArtColor.Rgba(255, 248, 224, 1));
            Tick(into, p, g, w.x, tick, alpha);
            Tick(into, p, g, w.y, tick, alpha);
            into.Add(CanvasShape.Line(p + new double2(0, -g - 10), p + new double2(0, -g + 10),
                CanvasPaint.Solid(ArtColor.Rgba(255, 248, 224, .9)), alpha, 2));
            if (!active) return;
            var f2 = math.saturate(fr);
            Ring(into, p, g - 15, 0, f2, 9, Dark, alpha);
            Ring(into, p, g - 15, 0, f2, 5, past ? ArtColor.Rgba(255, 90, 42, 1) : ArtColor.Rgba(255, 154, 60, 1),
                alpha);
            var dir = Dir(f2);
            var knob = p + dir * g;
            var knobR = inside ? 10.5 : 9;
            into.Add(CanvasShape.Arc(knob, knobR, 0, Full, CanvasPaint.Solid(inside ? ArtColor.Rgba(255, 251, 230, 1)
                : past ? ArtColor.Rgba(255, 176, 144, 1) : ArtColor.Rgba(255, 255, 255, 1)), alpha));
            into.Add(CanvasShape.Arc(knob, knobR, 0, Full, CanvasPaint.Solid(ArtColor.Rgba(26, 15, 8, .95)), alpha, 3));
            into.Add(CanvasShape.Line(p + dir * (g - 20), p + dir * (g - 10),
                CanvasPaint.Solid(ArtColor.Rgba(26, 15, 8, .6)), alpha, 2));
        }

        private static void Tick(List<CanvasShape> into, double2 p, double g, double x, CanvasPaint paint, double alpha)
        {
            var d = Dir(x);
            into.Add(CanvasShape.Line(p + d * (g - 10), p + d * (g + 10), paint, alpha, 2.5));
        }

        // HTML: _gwMedidor, an(x) = −π/2 + x·TAU.
        private static double Angle(double x) => -math.PI_DBL / 2 + x * Tau;

        private static double2 Dir(double x) => new double2(math.cos(Angle(x)), math.sin(Angle(x)));

        private static void Ring(List<CanvasShape> into, double2 p, double radius, double x0, double x1, double width,
            ArtColor color, double alpha) =>
            into.Add(CanvasShape.Arc(p, radius, Angle(x0), Angle(x1), CanvasPaint.Solid(color), alpha, width));

        // HTML: G1, 1 − (1 − e)³.
        private static double OutCubic(double e) => 1 - math.pow(1 - e, 3);

        // HTML: x.toFixed(d) nas cores rgba(…): arredonda o valor exato do double, com o empate para cima. O G17 tem
        // dígitos bastantes para decidir; o decimal arredonda sem o erro da conta em double.
        private static double JsToFixed(double x, int digits)
        {
            Span<char> buf = stackalloc char[32];
            x.TryFormat(buf, out var n, "G17", CultureInfo.InvariantCulture);
            var d = decimal.Parse(buf.Slice(0, n), NumberStyles.Float, CultureInfo.InvariantCulture);
            return (double)Math.Round(d, digits, MidpointRounding.AwayFromZero);
        }
    }
}
