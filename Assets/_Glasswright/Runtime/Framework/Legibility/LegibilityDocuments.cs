using System.Collections.Generic;
using Glasswright.Core.Options;
using UnityEngine.UIElements;

namespace Glasswright.Framework.Legibility
{
    /// <summary>
    /// H · põe nos documentos as classes de leitura e a folha delas (Themes/Legibility.uss; HTML: gw102-forma, gw102-amplo e
    /// gw102-opaco no elemento html). As telas são achadas pelo painel; os papéis em textura própria, cada um com o painel
    /// dele, se registram aqui.
    /// </summary>
    public static class LegibilityDocuments
    {
        public const string PrintClass = "gw-forma";
        public const string WideClass = "gw-amplo";
        public const string WideBenchClass = "gw-amplo--mesa";
        public const string SolidClass = "gw-opaco";
        public const string ContrastClass = "gw-contraste";
        public const string TextClass = "gw-texto";

        private static readonly List<UIDocument> Papers = new List<UIDocument>();

        private static readonly List<StyleSheet> TextSheets = new List<StyleSheet>();

        private static StyleSheet _sheet;

        /// <summary>As opções valendo agora, para quem calcula o tamanho da letra no código.</summary>
        public static TextLegibility Current { get; private set; }

        public static void Register(UIDocument paper)
        {
            if (!Papers.Contains(paper)) Papers.Add(paper);
            Mark(paper.rootVisualElement, Current, false);
        }

        public static void Unregister(UIDocument paper) => Papers.Remove(paper);

        /// <param name="sheet">A folha das classes (Legibility.uss), que só fica na raiz com alguma opção ligada.</param>
        /// <param name="textSheet">A folha do tamanho do texto (TextSize_*.uss); nula no tamanho normal.</param>
        /// <param name="legibility">As opções de leitura.</param>
        /// <param name="panels">Um documento de cada painel de tela.</param>
        /// <param name="benchOpen">Na bancada o espaço vale para todo o texto; na casa, só para os textos longos.</param>
        public static void Apply(StyleSheet sheet, StyleSheet textSheet, TextLegibility legibility,
            IReadOnlyList<UIDocument> panels, bool benchOpen)
        {
            _sheet = sheet;
            if (textSheet != null && !TextSheets.Contains(textSheet)) TextSheets.Add(textSheet);
            Current = legibility;
            for (var i = 0; i < panels.Count; i++)
            {
                var tree = panels[i] != null ? panels[i].rootVisualElement?.panel?.visualTree : null;
                if (tree == null) continue;
                for (var j = 0; j < tree.childCount; j++)
                {
                    Mark(tree[j], legibility, benchOpen);
                    MarkText(tree[j], textSheet);
                }
            }
            foreach (var paper in Papers)
                if (paper != null) Mark(paper.rootVisualElement, legibility, false);
        }

        // Os papéis em textura ficam de fora: no HTML são canvas, e só o corpo da carta cresce (LetterPaperView).
        private static void MarkText(VisualElement root, StyleSheet textSheet)
        {
            foreach (var sheet in TextSheets)
                if (sheet != textSheet && root.styleSheets.Contains(sheet)) root.styleSheets.Remove(sheet);
            if (textSheet != null && !root.styleSheets.Contains(textSheet)) root.styleSheets.Add(textSheet);
            root.EnableInClassList(TextClass, textSheet != null);
        }

        private static void Mark(VisualElement root, TextLegibility legibility, bool benchOpen)
        {
            if (root == null || _sheet == null) return;
            var on = !legibility.Equals(default);
            if (on != root.styleSheets.Contains(_sheet))
            {
                if (on) root.styleSheets.Add(_sheet);
                else root.styleSheets.Remove(_sheet);
            }
            root.EnableInClassList(PrintClass, legibility.PrintLettering);
            root.EnableInClassList(WideClass, legibility.WideSpacing);
            root.EnableInClassList(WideBenchClass, legibility.WideSpacing && benchOpen);
            root.EnableInClassList(SolidClass, legibility.SolidBackground);
            root.EnableInClassList(ContrastClass, legibility.HighContrast);
        }
    }
}
