using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Glasswright.Editor.UI
{
    /// <summary>
    /// H · gera Themes/TextSize_125.uss … TextSize_200.uss, as folhas da opção "Tamanho do texto", a partir das folhas das
    /// telas. O USS não tem calc() nem em: no HTML a letra é calc(px * var(--ts)) na bancada e em na casa. Rode de novo
    /// depois de mudar um tamanho de letra; TextSizeSheetsTests acusa a folha desatualizada.
    /// </summary>
    public static class TextSizeSheets
    {
        public const string RootClass = "gw-texto";

        private const string Ui = "Assets/_Glasswright/UI/";
        private const string PrintClass = ".gw-forma ";

        /// <summary>Os tamanhos além do normal, em %.</summary>
        public static readonly IReadOnlyList<int> Percents = new[] { 125, 150, 175, 200 };

        // A casa: tudo em em no HTML, então a caixa cresce com a letra (HTML: Q0, Li.style.fontSize).
        private static readonly string[] Boxes =
        {
            "Hud/Banner", "Hud/BenchBack", "Hud/Captions", "Hud/Confirm", "Hud/DayCard", "Hud/HudControls", "Hud/HudNail",
            "Hud/HudStatus", "Hud/Pause", "Characters/CharacterStage",
        };

        // A bancada, as Opções e a pasta: só a letra cresce (HTML: --ts no #palco).
        private static readonly string[] Letters =
        {
            "Bench/BenchEnd", "Bench/BenchGestureLabel", "Bench/BenchHints", "Bench/BenchNotices", "Bench/BenchPhases",
            "Bench/BenchPiles", "Bench/BenchPrepare", "Bench/BenchSecret", "Bench/BenchToolbar", "Bench/BenchTopBar",
            "Bench/PolishOverlay", "Bench/SolderOverlay", "Paper/GalleryFolder", "Paper/Options",
        };

        // O teto de quem não cabe em 200%, pelo começo da classe; vale a primeira linha que serve.
        private static readonly (string Prefix, int Max)[] Caps =
        {
            (".gw-balloon", 150), (".gw-pausa", 150), (".gw-op__titulo", 125), (".gw-op__ajuda", 150),
            (".gw-dicas", 125), (".gw-levantar", 125), (".ada-tag", 200), (".gw103-estojo", 150), (".gw-pasta", 110),
        };

        private static readonly Dictionary<string, int> FileCaps = new Dictionary<string, int>
        {
            ["Bench/BenchTopBar"] = 110, ["Bench/BenchPhases"] = 125,
            ["Bench/BenchToolbar"] = 125, ["Bench/BenchPiles"] = 125, ["Bench/BenchEnd"] = 150,
        };

        // A solda e o polimento repetem classes das outras telas da mesa: as regras valem só dentro delas.
        private static readonly Dictionary<string, string[]> Scopes = new Dictionary<string, string[]>
        {
            ["Bench/SolderOverlay"] = new[] { ".gw-solda", ".ftq-polir" },
        };

        // A barra de dicas, mais larga, se centra no vão à esquerda do cartão da referência (x 1404); a grade da pasta
        // desce com o cabeçalho.
        private const string Extras = "\n.gw-texto .gw-dicas-faixa {\n    left: 150px;\n    right: 540px;\n}\n" +
                                      "\n.gw-texto .gw-pasta__grade {\n    top: 190px;\n}\n";

        // A coluna das ferramentas alarga para o nome caber.
        private static readonly string[] WideningBoxes = { ".t06-ferr", ".t06-ferr__botao" };

        private static readonly Regex Comment = new Regex(@"/\*.*?\*/", RegexOptions.Singleline);
        private static readonly Regex Rule = new Regex(@"([^{}]+)\{([^{}]*)\}");
        private static readonly Regex Pixels = new Regex(@"(-?\d+(?:\.\d+)?)px");
        private static readonly Regex BoxProperty =
            new Regex(@"^((min-|max-)?(width|height)|padding(-\w+)?|margin(-\w+)?|border(-\w+-\w+)?-radius)$");
        private static readonly Regex LetterProperty = new Regex("^(font-size|letter-spacing)$");
        private static readonly Regex ClassName = new Regex(@"\.[\w-]+");

        public static string PathOf(int percent) => Ui + "Themes/TextSize_" + percent + ".uss";

        [MenuItem("Glasswright/UI/Generate Text Size Sheets")]
        public static void Generate()
        {
            foreach (var percent in Percents)
            {
                File.WriteAllText(PathOf(percent), Build(percent));
                AssetDatabase.ImportAsset(PathOf(percent));
            }
        }

        /// <summary>O texto da folha de um tamanho.</summary>
        public static string Build(int percent)
        {
            var sheet = new StringBuilder();
            sheet.Append("/* H · tamanho do texto ").Append(percent)
                .Append("%. Gerado por Glasswright/UI/Generate Text Size Sheets: não editar à mão. */\n");
            var known = new Dictionary<string, int>();
            var owners = new Dictionary<string, string>();
            foreach (var file in Boxes) Scale(sheet, file, percent, true, known, owners);
            foreach (var file in Letters) Scale(sheet, file, percent, false, known, owners);
            ScalePrintLettering(sheet, known);
            return sheet.Append(Extras).ToString();
        }

        private static void Scale(StringBuilder sheet, string file, int percent, bool boxes,
            Dictionary<string, int> known, Dictionary<string, string> owners)
        {
            foreach (var (selectors, body) in RulesOf(file))
            {
                // A figura e a ponta do balão são desenho.
                if (selectors.All(s => s.Contains("gw-figure") || s.Contains("__tail"))) continue;
                var own = Math.Min(percent, CapOf(file, selectors[0]));
                var lines = Lines(body, own, boxes || WideningBoxes.Contains(selectors[0]));
                if (lines.Count == 0) continue;
                if (Scopes.TryGetValue(file, out var scopes))
                {
                    Write(sheet, scopes.SelectMany(scope => selectors.Select(s => "." + RootClass + " " + scope + " " + s)), lines);
                    continue;
                }
                if (lines.Any(l => l.StartsWith("font-size")))
                    foreach (var s in selectors)
                    {
                        if (owners.TryGetValue(LastClass(s), out var owner) && owner != file)
                            throw new InvalidOperationException($"{s} está em {owner} e em {file}: a folha é uma só, dê um escopo a uma delas.");
                        owners[LastClass(s)] = file;
                        known[LastClass(s)] = own;
                    }
                Write(sheet, selectors.Select(s => "." + RootClass + " " + s), lines);
            }
        }

        private static int CapOf(string file, string selector)
        {
            foreach (var (prefix, max) in Caps)
                if (selector.StartsWith(prefix)) return max;
            return FileCaps.TryGetValue(file, out var cap) ? cap : 200;
        }

        // A letra de forma tem tamanhos próprios (Legibility.uss), que também crescem nas mesmas telas.
        private static void ScalePrintLettering(StringBuilder sheet, Dictionary<string, int> known)
        {
            foreach (var (selectors, body) in RulesOf("Themes/Legibility"))
            {
                var mine = selectors.Where(s => s.StartsWith(PrintClass) && known.ContainsKey(LastClass(s))).ToList();
                if (mine.Count == 0) continue;
                var lines = Lines(body, mine.Min(s => known[LastClass(s)]), false).Where(l => l.StartsWith("font-size")).ToList();
                if (lines.Count > 0) Write(sheet, mine.Select(s => "." + RootClass + s), lines);
            }
        }

        private static IEnumerable<(List<string> Selectors, string Body)> RulesOf(string file)
        {
            var text = Comment.Replace(File.ReadAllText(Ui + file + ".uss"), "");
            foreach (Match rule in Rule.Matches(text))
                yield return (rule.Groups[1].Value.Split(',').Select(s => s.Trim()).ToList(), rule.Groups[2].Value);
        }

        private static List<string> Lines(string body, int percent, bool boxes)
        {
            var lines = new List<string>();
            foreach (var declaration in body.Split(';'))
            {
                var colon = declaration.IndexOf(':');
                if (colon < 0) continue;
                var name = declaration.Substring(0, colon).Trim();
                var value = declaration.Substring(colon + 1).Trim();
                if (!LetterProperty.IsMatch(name) && !(boxes && BoxProperty.IsMatch(name))) continue;
                if (!Pixels.IsMatch(value)) continue;
                lines.Add(name + ": " + Pixels.Replace(value, m => Times(m.Groups[1].Value, percent)));
            }
            return lines;
        }

        private static string Times(string pixels, int percent)
        {
            var value = double.Parse(pixels, CultureInfo.InvariantCulture) * percent / 100;
            return (Math.Floor(value * 10 + 0.5) / 10).ToString(CultureInfo.InvariantCulture) + "px";
        }

        private static string LastClass(string selector)
        {
            var classes = ClassName.Matches(selector);
            return classes.Count == 0 ? selector : classes[classes.Count - 1].Value;
        }

        private static void Write(StringBuilder sheet, IEnumerable<string> selectors, List<string> lines)
        {
            sheet.Append('\n').Append(string.Join(",\n", selectors)).Append(" {\n");
            foreach (var line in lines) sheet.Append("    ").Append(line).Append(";\n");
            sheet.Append("}\n");
        }
    }
}
