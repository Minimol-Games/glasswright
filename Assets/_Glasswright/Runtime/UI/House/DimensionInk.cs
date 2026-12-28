using System.Globalization;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C09, C01 · as cotas da janela, a lápis e a tinta, na ficha da medição e no desenho da encomenda. HTML: GWcotasDraw.
    /// </summary>
    internal static class DimensionInk
    {
        /// <summary>Da linha de base ao topo da caixa do Label: a ascendente da Cormorant Garamond.</summary>
        public const float Ascent = 0.924f;

        private static readonly Color Ink = new Color(59 / 255f, 42 / 255f, 20 / 255f);
        private static readonly Color Pen = new Color(96 / 255f, 88 / 255f, 74 / 255f, 0.75f);
        private static readonly Color Focus = new Color(122 / 255f, 74 / 255f, 16 / 255f);

        /// <summary>Põe o número da cota, e a precisão ao lado ou embaixo quando há uma.</summary>
        public static void Write(DimensionSketch sketch, WindowDimension d, bool known, Label value, Label precision, string precisionText,
            float mainSize, float smallSize, float labelWidth)
        {
            var line = sketch.Line(d, known);
            var at = Anchor(line, (float)sketch.Unit);
            var u = (float)sketch.Unit;
            var precise = !string.IsNullOrEmpty(precisionText);
            precision.style.display = precise ? DisplayStyle.Flex : DisplayStyle.None;
            if (!precise)
            {
                Place(value, at, mainSize, labelWidth / 2, TextAnchor.UpperCenter, line.Vertical);
                return;
            }
            if (line.Vertical)
            {
                precision.text = "\u00B7 " + precisionText;
                Place(value, at, mainSize, labelWidth + 0.15f * u, TextAnchor.UpperRight, true);
                Place(precision, at, smallSize, -0.15f * u, TextAnchor.UpperLeft, true);
                return;
            }
            precision.text = precisionText;
            Place(value, at, mainSize, labelWidth / 2, TextAnchor.UpperCenter, false);
            Place(precision, at + new Vector2(0, 1.05f * u), smallSize, labelWidth / 2, TextAnchor.UpperCenter, false);
        }

        /// <summary>HTML: NV.precTxt.</summary>
        public static string Precision(DimensionKind kind, MeasureGrade grade, CultureInfo culture)
        {
            if (kind == DimensionKind.Radius)
                return "\u00B1" + (grade == MeasureGrade.Exact ? 1 : grade == MeasureGrade.Good ? 2 : 4) + " cm";
            return "\u00B1" + (grade == MeasureGrade.Exact ? 0.5 : grade == MeasureGrade.Good ? 1 : 3).ToString("0.#", culture) + "%";
        }

        /// <summary>A corda da nascente, de imposta a imposta, com os dois blocos de pedra.</summary>
        public static void DrawSpringing(Painter2D p, DimensionSketch sketch)
        {
            var u = (float)sketch.Unit;
            float left = (float)sketch.Window.x, right = left + (float)sketch.Window.z, y = (float)sketch.SpringY;
            p.strokeColor = Pen;
            p.lineWidth = u * 0.07f;
            p.BeginPath();
            Dashed(p, new Vector2(left - u * 0.5f, y), new Vector2((float)sketch.SpringEndX, y), u * 0.35f, u * 0.35f);
            p.Stroke();
            p.fillColor = Pen;
            Block(p, left, y, u);
            Block(p, right, y, u);
        }

        /// <summary>A linha de uma cota: a tinta quando conhecida, tracejada a lápis enquanto falta.</summary>
        public static void DrawDimension(Painter2D p, DimensionSketch sketch, WindowDimension d, bool known, bool focus)
        {
            var u = (float)sketch.Unit;
            var line = sketch.Line(d, known);
            Vector2 a = V(line.From), b = V(line.To);
            p.strokeColor = known ? Ink : focus ? Focus : Pen;
            p.lineWidth = u * (known || focus ? 0.11f : 0.08f);
            p.BeginPath();
            if (known) Segment(p, a, b);
            else Dashed(p, a, b, u * 0.5f, u * 0.4f);
            var tick = line.Vertical ? new Vector2(u * 0.4f, 0) : new Vector2(0, u * 0.4f);
            Segment(p, a - tick, a + tick);
            Segment(p, b - tick, b + tick);
            p.Stroke();
            if (!known || d.Kind != DimensionKind.Radius) return;
            // HTML: o X na ponta seca do compasso.
            p.lineWidth = u * 0.1f;
            p.BeginPath();
            Segment(p, b + new Vector2(-u, -u) * 0.4f, b + new Vector2(u, u) * 0.4f);
            Segment(p, b + new Vector2(u, -u) * 0.4f, b + new Vector2(-u, u) * 0.4f);
            p.Stroke();
        }

        public static Vector2 V(double2 v) => new Vector2((float)v.x, (float)v.y);

        // HTML: 1,15u à direita da coluna, no meio dela; ou 1,45u abaixo da linha.
        private static Vector2 Anchor(SketchLine line, float u)
        {
            var mid = V((line.From + line.To) / 2);
            return mid + (line.Vertical ? new Vector2(1.15f * u, 0) : new Vector2(0, 1.45f * u));
        }

        // Põe a linha de base do texto na âncora; o girado roda −90° em volta dela.
        private static void Place(Label label, Vector2 at, float size, float originX, TextAnchor align, bool rotated)
        {
            label.style.left = at.x - originX;
            label.style.top = at.y - Ascent * size;
            label.style.unityTextAlign = align;
            label.style.transformOrigin = new TransformOrigin(originX, Ascent * size);
            label.style.rotate = new Rotate(Angle.Degrees(rotated ? -90 : 0));
        }

        private static void Block(Painter2D p, float x, float y, float u)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x - u * 0.35f, y - u * 0.2f));
            p.LineTo(new Vector2(x + u * 0.35f, y - u * 0.2f));
            p.LineTo(new Vector2(x + u * 0.35f, y + u * 0.2f));
            p.LineTo(new Vector2(x - u * 0.35f, y + u * 0.2f));
            p.ClosePath();
            p.Fill();
        }

        private static void Segment(Painter2D p, Vector2 a, Vector2 b)
        {
            p.MoveTo(a);
            p.LineTo(b);
        }

        private static void Dashed(Painter2D p, Vector2 a, Vector2 b, float dash, float gap)
        {
            var length = Vector2.Distance(a, b);
            if (length <= 0) return;
            var dir = (b - a) / length;
            for (var t = 0f; t < length; t += dash + gap) Segment(p, a + dir * t, a + dir * Mathf.Min(t + dash, length));
        }
    }
}
