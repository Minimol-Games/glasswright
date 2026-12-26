using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E05, E08 · a moldura de "Como funciona": a figura parada da ferramenta e o que ela diz, na língua do jogo (HTML: DEMOS no
    /// instante 0,7, o quadro do movimento reduzido, e label). O estilo está em ToolDemo.uss.
    /// </summary>
    internal static class ToolDemo
    {
        private const string BoxClass = "gw-demo__legendas";

        /// <summary>Põe a figura no fundo da moldura e cada legenda na sua parte da largura.</summary>
        internal static void Show(VisualElement frame, Texture2D picture, string[] captions)
        {
            frame.style.backgroundImage = picture;
            var box = frame.Q(className: BoxClass);
            if (box == null)
            {
                box = new VisualElement { pickingMode = PickingMode.Ignore };
                box.AddToClassList(BoxClass);
                frame.Add(box);
            }
            box.Clear();
            foreach (var caption in captions)
            {
                var cell = new VisualElement { pickingMode = PickingMode.Ignore };
                cell.AddToClassList("gw-demo__celula");
                var label = new Label(caption) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("gw-demo__legenda");
                cell.Add(label);
                box.Add(cell);
            }
        }

        /// <summary>As legendas de um texto da tabela, separadas por "|".</summary>
        internal static string[] Captions(string text) =>
            string.IsNullOrEmpty(text) ? new string[0] : text.Split('|');
    }
}
