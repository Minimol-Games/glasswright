using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// A sombra de um papel (HTML: box-shadow), desenhada pelo pai: o que um elemento desenha fica por cima do próprio fundo.
    /// </summary>
    internal static class PaperShadow
    {
        /// <summary>
        /// Põe a sombra preta de <paramref name="alpha"/> embaixo de <paramref name="paper"/>, com o giro e o deslocamento dele.
        /// </summary>
        internal static void Under(VisualElement paper, Vector2 offset, float blur, float alpha)
        {
            var parent = paper.parent;
            var color = new Color(0, 0, 0, SoftShadow.DarkAlpha(alpha));
            parent.generateVisualContent += ctx => Cast(ctx, paper, offset, color, blur);
            paper.RegisterCallback<GeometryChangedEvent>(_ => parent.MarkDirtyRepaint());
        }

        /// <summary>
        /// O mesmo para todos os filhos de <paramref name="parent"/>, que são trocados com a tela aberta: chamar uma vez, e
        /// <see cref="Follow"/> em cada filho novo.
        /// </summary>
        internal static void UnderChildren(VisualElement parent, Vector2 offset, float blur, float alpha)
        {
            var color = new Color(0, 0, 0, SoftShadow.DarkAlpha(alpha));
            parent.generateVisualContent += ctx =>
            {
                foreach (var paper in parent.Children()) Cast(ctx, paper, offset, color, blur);
            };
        }

        /// <summary>Redesenha a sombra quando o papel ganha lugar.</summary>
        internal static void Follow(VisualElement paper) =>
            paper.RegisterCallback<GeometryChangedEvent>(_ => paper.parent?.MarkDirtyRepaint());

        private static void Cast(MeshGenerationContext ctx, VisualElement paper, Vector2 offset, Color color, float blur)
        {
            var style = paper.resolvedStyle;
            if (style.display == DisplayStyle.None) return;
            var at = Place(paper.layout, style.translate);
            // A sombra gira com o papel, e o deslocamento também.
            SoftShadow.Draw(ctx, new Rect(at.position + offset, at.size), color, blur, style.rotate.angle.ToRadians(), at.center);
        }

        /// <summary>O lugar do papel no pai, com a aba puxada para fora.</summary>
        internal static Rect Place(Rect layout, Vector3 translate) =>
            new Rect(layout.position + (Vector2)translate, layout.size);
    }
}
