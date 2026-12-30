using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// O papel da Gazeta e a sombra em volta dela (HTML: gw94GzCss, .gw94Gz e .gw94Ov.gz), por cima da cor do USS.
    /// </summary>
    internal static class NewsPaper
    {
        // HTML: radial-gradient(ellipse at 20% 10%, rgba(255,255,255,.35), transparent 60%).
        private const float LightAlpha = 0.35f, LightReach = 0.6f;

        // HTML: repeating-linear-gradient(0deg, rgba(90,70,40,.035) 0 1px, transparent 1px 3px); .05 em luz linear.
        private const float LineStep = 3f;
        private static readonly Color Line = new Color(90 / 255f, 70 / 255f, 40 / 255f, 0.05f);

        // HTML: radial-gradient(ellipse at 50% 42%, rgba(46,30,16,.82), rgba(12,7,3,.95) 75%).
        private static readonly Color Near = new Color(46 / 255f, 30 / 255f, 16 / 255f, 0.82f);
        private static readonly Color Far = new Color(12 / 255f, 7 / 255f, 3 / 255f, 0.95f);
        private const float VeilStop = 0.75f;

        // O tom médio da loja atrás do véu, para passar a opacidade do navegador à luz linear.
        private const float RoomTone = 0.5f;
        private const int Columns = 40, Rows = 26;

        /// <summary>A opacidade da luz branca num ponto da folha: a elipse vai até o canto mais longe.</summary>
        internal static float LightAt(Vector2 point, Vector2 size) =>
            LightAlpha * (1 - Mathf.Clamp01(Ellipse(point, size, new Vector2(0.2f, 0.1f)) / LightReach));

        /// <summary>A cor e a opacidade do véu num ponto da tela, como o navegador as mistura.</summary>
        internal static Color VeilAt(Vector2 point, Vector2 size) =>
            Color.Lerp(Near, Far, Ellipse(point, size, new Vector2(0.5f, 0.42f)) / VeilStop);

        internal static void DrawVeil(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            PaperGrid.Fill(ctx, size, Columns, Rows, 0, p =>
            {
                var veil = VeilAt(p, size);
                veil.a = SoftShadow.LinearAlpha(RoomTone, veil.g, veil.a);
                return veil;
            });
        }

        internal static void DrawSheet(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            PaperGrid.Fill(ctx, size, Columns, Rows, 0, p => new Color(1, 1, 1, LightAt(p, size)));
            var count = Mathf.FloorToInt((size.y - 1) / LineStep);
            if (count <= 0) return;
            var mesh = ctx.Allocate(count * 4, count * 6);
            for (var i = 0; i < count; i++)
            {
                var y = size.y - (i + 1) * LineStep - 1;
                PaperQuad.Add(mesh, i, new Vector2(0, y), new Vector2(size.x, y), new Vector2(0, 1), Line);
            }
        }

        // A distância ao centro em raios da elipse: o canto mais longe fica em 1, e cada raio é √2 vezes o lado mais longe.
        private static float Ellipse(Vector2 point, Vector2 size, Vector2 centre)
        {
            var far = new Vector2(Mathf.Max(centre.x, 1 - centre.x), Mathf.Max(centre.y, 1 - centre.y)) * Mathf.Sqrt(2);
            return new Vector2((point.x / size.x - centre.x) / far.x, (point.y / size.y - centre.y) / far.y).magnitude;
        }
    }
}
