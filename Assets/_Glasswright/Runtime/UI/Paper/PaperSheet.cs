using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// O papel das folhas do caderno e dos papéis soltos, por cima da cor do USS (HTML: .paper, a luz radial-gradient(circle at 20% 10%,
    /// rgba(255,255,255,.5), transparent 60%) e as linhas de 1 px a cada 4; .k-cad .pg, a sombra da lombada
    /// inset 22px 0 26px -18px rgba(60,40,20,.5)).
    /// </summary>
    internal static class PaperSheet
    {
        private const float LightAlpha = 0.5f;
        private const float LightReach = 0.6f;
        private const float LineStep = 4f;
        private const float SpineOffset = 22f, SpineSpread = -18f, SpineBlur = 26f, SpineAlpha = 0.5f;
        private const int Columns = 40, Rows = 24;

        // HTML: rgba(120,90,40,.035); em luz linear, os mesmos bytes pedem .05.
        private static readonly Color Line = new Color(120 / 255f, 90 / 255f, 40 / 255f, 0.05f);
        private static readonly Color Spine = new Color(60 / 255f, 40 / 255f, 20 / 255f);
        private const float PaperGreen = 230 / 255f;

        /// <summary>A opacidade da luz branca num ponto da folha: o círculo vai até o canto mais longe.</summary>
        internal static float LightAt(Vector2 point, Vector2 size)
        {
            var centre = new Vector2(size.x * 0.2f, size.y * 0.1f);
            var far = Vector2.Distance(centre, size) * LightReach;
            return LightAlpha * (1 - Mathf.Clamp01(Vector2.Distance(point, centre) / far));
        }

        /// <summary>A opacidade da sombra da lombada a <paramref name="distance"/> px dela, como o navegador a mistura.</summary>
        internal static float SpineAt(float distance)
        {
            var z = (distance - SpineOffset - SpineSpread) / (SpineBlur / 2);
            return SpineAlpha * (1 - SoftShadow.Normal(z));
        }

        /// <summary>Desenha a luz, as linhas e a sombra; <paramref name="left"/> é a folha com a lombada à direita.</summary>
        internal static void Draw(MeshGenerationContext ctx, bool left, float radius)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            PaperGrid.Fill(ctx, size, Columns, Rows, radius, p => new Color(1, 1, 1, LightAt(p, size)));
            Lines(ctx, size);
            // Os cantos da lombada são retos: sem o recorte, que afastaria a sombra do meio do livro.
            PaperGrid.Fill(ctx, size, Columns * 2, 1, 0, p => new Color(Spine.r, Spine.g, Spine.b,
                SoftShadow.LinearAlpha(PaperGreen, Spine.g, SpineAt(left ? size.x - p.x : p.x))));
        }

        /// <summary>Desenha a luz e as linhas de um papel solto, sem lombada.</summary>
        internal static void DrawLoose(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            PaperGrid.Fill(ctx, size, Columns, Rows, 0, p => new Color(1, 1, 1, LightAt(p, size)));
            Lines(ctx, size);
        }

        private static void Lines(MeshGenerationContext ctx, Vector2 size)
        {
            var count = Mathf.FloorToInt((size.y - 1) / LineStep);
            if (count <= 0) return;
            var mesh = ctx.Allocate(count * 4, count * 6);
            for (var i = 0; i < count; i++)
            {
                // HTML: 0deg sobe a partir do pé, e a linha é o primeiro pixel de cada passo.
                var y = size.y - (i + 1) * LineStep - 1;
                PaperQuad.Add(mesh, i, new Vector2(0, y), new Vector2(size.x, y), new Vector2(0, 1), Line);
            }
        }
    }
}
