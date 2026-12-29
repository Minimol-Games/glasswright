using UnityEngine;

namespace Glasswright.Framework.Picking
{
    /// <summary>
    /// A moldura tracejada em volta do alvo em foco nas telas 3D: onde ela fica e quando não aparece. Tudo em % da tela, a
    /// partir do alto. HTML: GWfocoForma (UI-09).
    /// </summary>
    public static class FocusFrame
    {
        private const float SideGap = .6f;
        private const float TopGap = 1f;
        private const float MinWidth = 3f;
        private const float MinHeight = 4f;
        private const float MaxSize = 45f;

        /// <summary>A moldura de um alvo; falso fora da tela ou grande demais (acima de 45% da largura ou da altura).</summary>
        public static bool TryPlace(Rect target, out Rect frame)
        {
            frame = default;
            if (target.xMax <= 0 || target.xMin >= 100 || target.yMax <= 0 || target.yMin >= 100) return false;
            var left = Mathf.Max(0, target.xMin - SideGap);
            var right = Mathf.Min(100, target.xMax + SideGap);
            var top = Mathf.Max(0, target.yMin - TopGap);
            var bottom = Mathf.Min(100, target.yMax + TopGap);
            // HTML: um lado pequeno demais põe os dois no mínimo.
            if (right - left < MinWidth || bottom - top < MinHeight)
            {
                left = (left + right) / 2 - MinWidth / 2;
                right = left + MinWidth;
                top = (top + bottom) / 2 - MinHeight / 2;
                bottom = top + MinHeight;
            }
            if (right - left > MaxSize || bottom - top > MaxSize) return false;
            frame = Rect.MinMaxRect(left, top, right, bottom);
            return true;
        }
    }
}
