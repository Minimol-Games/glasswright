using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Glasswright.Core.Options;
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
            (".gw-balloon", 150), (".gw-pausa", 150), (".gw-op__titulo", 125), (".gw-op__ajuda", 150), (".gw-op__tecla", 150),
            (".gw-dicas", 125), (".gw-levantar", 125), (".ada-tag", 200), (".gw103-estojo", 150), (".gw-pasta", 110),
        };

        private static readonly Dictionary<string, int> FileCaps = new Dictionary<string, int>
        {
            ["Bench/BenchTopBar"] = 110, ["Bench/BenchPhases"] = 125,
            ["Bench/BenchToolbar"] = 125, ["Bench/BenchPiles"] = 125, ["Bench/BenchEnd"] = 150,
        };

        // Os papéis crescem menos e só em partes (HTML: cssL8), cada uma com a classe de fora como escopo, porque dividem
        // classes. O balcão da Glass Co. não tem folga e fica como está. A mesma classe em dois escopos fica com o último.
        private static readonly PaperRegion[] Papers =
        {
            new PaperRegion("Notebook", ".gw-cad__folha", 200, true, ".gw-cad__carta-nav", ".gw-cad__janela", ".gw-cad__mini-moldura"),
            new PaperRegion("Notebook", ".gw-cad__abas", 112, true),
            new PaperRegion("Notebook", ".gw-cad__dica-faixa", 112, true),
            new PaperRegion("Notebook", ".gw-loja__pergunta", 150, true),
            new PaperRegion("GlassCo", ".gw-loja__pergunta", 150, true),
            new PaperRegion("Notebook", ".gw-loja__dica-faixa", 112, true),
            new PaperRegion("GlassCo", ".gw-loja__dica-faixa", 112, true),
            new PaperRegion("Notebook", ".gw-ferr__ficha", 200, true),
            new PaperRegion("ToolShelf", ".gw-ferr__ficha", 200, true, ".gw-ferr__demo", ".gw-ferr__trilho", ".gw-ferr__botao"),
            new PaperRegion("Notebook", ".gw-est__folha", 200, true),
            new PaperRegion("RackLedger", ".gw-est__folha", 200, true),
            new PaperRegion("RackLedger", ".gw-est__bilhete", 150, false),
            new PaperRegion("RecordCatalogue", ".gw-disco", 110, false),
            new PaperRegion("RecordCatalogue", ".gw-disco__canhoto", 130, true),
            new PaperRegion("BoardShelf", ".gw-pran__ficha", 150, true),
        };

        // A tabela da estante tem quatro colunas de largura fixa, já encostadas: não cresce.
        private static readonly string[] Table =
        {
            ".gw-est__linha", ".gw-est__coluna", ".gw-est__familia", ".gw-est__estoque", ".gw-est__caminho", ".gw-est__pede",
            ".gw-est__contagem", ".gw-est__quanto", ".gw-est__riscos", ".gw-est__grupo", ".gw-est__mais", ".gw-est__lapis",
            ".gw-est__nada", ".gw-est__falta", ".gw-est__ha", ".gw-est__ficha",
        };

        // A solda e o polimento repetem classes das outras telas da mesa: as regras valem só dentro delas.
        private static readonly Dictionary<string, string[]> Scopes = new Dictionary<string, string[]>
        {
            ["Bench/SolderOverlay"] = new[] { ".gw-solda", ".ftq-polir" },
        };

        // A barra de dicas, mais larga, se centra no vão à esquerda do cartão da referência (x 1404); a grade da pasta
        // desce com o cabeçalho, e a miniatura encolhe para o aviso caber.
        private const string Extras = "\n.gw-texto .gw-dicas-faixa {\n    left: 150px;\n    right: 540px;\n}\n" +
                                      "\n.gw-texto .gw-pasta__grade {\n    top: 176px;\n}\n" +
                                      "\n.gw-texto .gw-pasta__previa {\n    height: 64px;\n}\n";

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
            var known = new List<Known>();
            var owners = new Dictionary<string, string>();
            foreach (var file in Boxes) Scale(sheet, file, percent, true, known, owners);
            foreach (var file in Letters) Scale(sheet, file, percent, false, known, owners);
            foreach (var paper in Papers) ScalePaper(sheet, paper, TextLegibility.PaperPercentOf(percent), known);
            ScalePrintLettering(sheet, known);
            return sheet.Append(Extras).Append(PaperExtras(percent)).ToString();
        }

        private static void Scale(StringBuilder sheet, string file, int percent, bool boxes,
            List<Known> known, Dictionary<string, string> owners)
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
                    foreach (var scope in scopes) Learn(known, scope, selectors, lines, own);
                    Write(sheet, scopes.SelectMany(scope => selectors.Select(s => "." + RootClass + " " + scope + " " + s)), lines);
                    continue;
                }
                if (lines.Any(l => l.StartsWith("font-size")))
                    foreach (var s in selectors)
                    {
                        if (owners.TryGetValue(LastClass(s), out var owner) && owner != file)
                            throw new InvalidOperationException($"{s} está em {owner} e em {file}: a folha é uma só, dê um escopo a uma delas.");
                        owners[LastClass(s)] = file;
                    }
                Learn(known, null, selectors, lines, own);
                Write(sheet, selectors.Select(s => "." + RootClass + " " + s), lines);
            }
        }

        private static int CapOf(string file, string selector)
        {
            foreach (var (prefix, max) in Caps)
                if (selector.StartsWith(prefix)) return max;
            return FileCaps.TryGetValue(file, out var cap) ? cap : 200;
        }

        private static void ScalePaper(StringBuilder sheet, PaperRegion paper, double percent, List<Known> known)
        {
            foreach (var (selectors, body) in RulesOf("Paper/" + paper.File))
            {
                var mine = selectors.Where(s => !paper.Left.Any(s.StartsWith) && !s.Contains(".unity-") && s != paper.Scope).ToList();
                if (mine.Count == 0) continue;
                var table = Table.Any(t => mine[0] == t || mine[0].StartsWith(t + " ") || mine[0].StartsWith(t + "-"));
                if (table) continue;
                var own = Math.Min(percent, paper.Cap);
                var lines = Lines(body, own, paper.Boxes);
                if (lines.Count == 0) continue;
                Learn(known, paper.Scope, mine, lines, own);
                Write(sheet, mine.Select(s => "." + RootClass + " " + paper.Scope + " " + s), lines);
            }
        }

        // O que só muda de lugar com o texto maior, em qualquer tamanho.
        private static string PaperExtras(int percent)
        {
            var paper = TextLegibility.PaperPercentOf(percent);
            var extras = "\n.gw-texto .gw-cad__folha .gw-cad__carta {\n    top: " + Times("36", paper) + ";\n}\n" +
                         "\n.gw-texto .gw-cad__carta-nav .gw-cad__vazado-texto {\n    font-size: 20px;\n}\n" +
                         "\n.gw-texto .gw-cad__folha .gw-cad__carta-nav > .gw-cad__botao-vazado {\n    height: 42px;\n    padding: 0 14px;\n}\n" +
                         // HTML: .k-cad .steps, flex-wrap, e os passos com flex 0 0 22%.
                         "\n.gw-texto .gw-cad__folha .gw-cad__trilha {\n    flex-wrap: wrap;\n}\n" +
                         "\n.gw-texto .gw-cad__folha .gw-cad__marco {\n    flex-grow: 0;\n    flex-basis: 25%;\n    margin-bottom: 8px;\n}\n" +
                         "\n.gw-texto .gw-cad__folha .gw-cad__vidro-linha {\n    flex-wrap: wrap;\n}\n" +
                         "\n.gw-texto .gw-cad__folha .gw-cad__vidro-linha > Label {\n    flex-shrink: 0;\n}\n" +
                         "\n.gw-texto .gw-est__folha .gw-est__cab {\n    white-space: normal;\n}\n" +
                         "\n.gw-texto .gw-cad__folha .gw-cad__recortes {\n    flex-wrap: wrap;\n}\n";
            // As três colunas da ficha viram linhas quando a palavra não cabe na largura.
            if (percent >= 150)
                extras += "\n.gw-texto .gw-ferr__ficha .gw-ferr__colunas {\n    flex-direction: column;\n}\n" +
                          "\n.gw-texto .gw-ferr__ficha .gw-ferr__coluna {\n    width: auto;\n}\n";
            return extras;
        }

        private static void Learn(List<Known> known, string scope, List<string> selectors, List<string> lines, double percent)
        {
            if (!lines.Any(l => l.StartsWith("font-size"))) return;
            foreach (var s in selectors) known.Add(new Known(scope, LastClass(s), percent));
        }

        // A letra de forma tem tamanhos próprios (Legibility.uss), que também crescem nas mesmas telas e escopos.
        private static void ScalePrintLettering(StringBuilder sheet, List<Known> known)
        {
            foreach (var (selectors, body) in RulesOf("Themes/Legibility"))
                foreach (var s in selectors.Where(s => s.StartsWith(PrintClass)))
                    foreach (var same in known.Where(k => k.Class == LastClass(s)).GroupBy(k => k.Scope))
                    {
                        var lines = Lines(body, same.Last().Percent, false).Where(l => l.StartsWith("font-size")).ToList();
                        var scope = same.Key == null ? "" : same.Key + " ";
                        if (lines.Count > 0)
                            Write(sheet, new[] { "." + RootClass + PrintClass + scope + s.Substring(PrintClass.Length) }, lines);
                    }
        }

        private readonly struct Known
        {
            public Known(string scope, string className, double percent)
            {
                Scope = scope;
                Class = className;
                Percent = percent;
            }

            public string Scope { get; }
            public string Class { get; }
            public double Percent { get; }
        }

        private readonly struct PaperRegion
        {
            public PaperRegion(string file, string scope, int cap, bool boxes, params string[] left)
            {
                File = file;
                Scope = scope;
                Cap = cap;
                Boxes = boxes;
                Left = left;
            }

            public string File { get; }
            public string Scope { get; }
            public int Cap { get; }
            public bool Boxes { get; }

            /// <summary>O que não cresce: desenhos e peças de tamanho fixo.</summary>
            public string[] Left { get; }
        }

        private static IEnumerable<(List<string> Selectors, string Body)> RulesOf(string file)
        {
            var text = Comment.Replace(File.ReadAllText(Ui + file + ".uss"), "");
            foreach (Match rule in Rule.Matches(text))
                yield return (rule.Groups[1].Value.Split(',').Select(s => s.Trim()).ToList(), rule.Groups[2].Value);
        }

        private static List<string> Lines(string body, double percent, bool boxes)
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

        private static string Times(string pixels, double percent)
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
