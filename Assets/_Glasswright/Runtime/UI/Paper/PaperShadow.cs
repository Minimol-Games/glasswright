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
            parent.generateVisualContent += ctx =>
            {
                var style = paper.resolvedStyle;
                if (style.display == DisplayStyle.None) return;
                var at = Place(paper.layout, style.translate);
                var angle = style.rotate.angle.ToRadians();
                // A sombra gira com o papel, e o deslocamento também.
                var turned = new Rect(at.position + offset, at.size);
                SoftShadow.Draw(ctx, turned, color, blur, angle, at.center);
            };
            paper.RegisterCallback<GeometryChangedEvent>(_ => parent.MarkDirtyRepaint());
        }

        /// <summary>O lugar do papel no pai, com a aba puxada para fora.</summary>
        internal static Rect Place(Rect layout, Vector3 translate) =>
            new Rect(layout.position + (Vector2)translate, layout.size);
    }
}
