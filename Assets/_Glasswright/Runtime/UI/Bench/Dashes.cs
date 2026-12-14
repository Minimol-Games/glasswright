using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D08 · o tracejado do canvas (setLineDash) para o Painter2D, que não o tem: o feltro dos tapetes e as bordas
    /// tracejadas do trilho (.com-tapete, .tap).
    /// </summary>
    internal static class Dashes
    {
        // O tracejado ao longo do contorno arredondado (o Painter2D não tem setLineDash): o contorno em segmentos curtos,
        // percorrido com o padrão traço/vão.
        private static readonly List<Vector2> Outline = new List<Vector2>();

        public static void RoundRect(Painter2D p, Rect r, float radius, float dash, float gap)
        {
            radius = Mathf.Min(radius, r.width / 2, r.height / 2);
            Outline.Clear();
            void Corner(Vector2 c, float from)
            {
                for (var i = 0; i <= 6; i++)
                {
                    var ang = (from + 90 * i / 6f) * Mathf.Deg2Rad;
                    Outline.Add(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius);
                }
            }
            Corner(new Vector2(r.xMax - radius, r.yMin + radius), -90);
            Corner(new Vector2(r.xMax - radius, r.yMax - radius), 0);
            Corner(new Vector2(r.xMin + radius, r.yMax - radius), 90);
            Corner(new Vector2(r.xMin + radius, r.yMin + radius), 180);
            // Começa no canto de cima à esquerda, depois do arco (o roundRect do canvas começa em x + r, y).
            Outline.Insert(0, new Vector2(r.xMin + radius, r.yMin));
            Outline.Add(new Vector2(r.xMin + radius, r.yMin));

            p.lineCap = LineCap.Butt;
            var on = true;
            var left = dash;
            for (var i = 0; i + 1 < Outline.Count; i++)
            {
                var a = Outline[i];
                var b = Outline[i + 1];
                var len = Vector2.Distance(a, b);
                var at = 0f;
                while (at < len)
                {
                    var step = Mathf.Min(left, len - at);
                    if (on)
                    {
                        p.BeginPath();
                        p.MoveTo(Vector2.Lerp(a, b, at / len));
                        p.LineTo(Vector2.Lerp(a, b, (at + step) / len));
                        p.Stroke();
                    }
                    at += step;
                    left -= step;
                    if (left <= 1e-4f)
                    {
                        on = !on;
                        left = on ? dash : gap;
                    }
                }
            }
        }


        /// <summary>
        /// Uma borda tracejada que acompanha o elemento (HTML: border 1px dashed), desenhada por cima do conteúdo dele.
        /// </summary>
        public static void Border(VisualElement element, Color color, float width, float radius, float dash, float gap)
        {
            element.generateVisualContent += ctx =>
            {
                var r = ctx.visualElement.layout;
                var rect = new Rect(width / 2, width / 2, r.width - width, r.height - width);
                if (rect.width <= 0 || rect.height <= 0) return;
                var p = ctx.painter2D;
                p.strokeColor = color;
                p.lineWidth = width;
                RoundRect(p, rect, radius, dash, gap);
            };
        }
    }
}
