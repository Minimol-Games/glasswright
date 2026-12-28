using System.Collections.Generic;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C01 · o quadro de encomendas da loja, num painel de 440 × 340: a ficha da encomenda em produção com os quatro
    /// passos e a silhueta da janela (ou a carta guardada, à espera do vidro) e as duas últimas entregues. HTML: ew.
    /// </summary>
    public sealed class OrderBoardPaperView : MonoBehaviour
    {
        private const int CanvasWidth = 440;
        private const int CanvasHeight = 340;
        private const string EmptyClass = "gw-quadro--vazio";
        private const string GuardedClass = "gw-quadro-ficha--guardada";
        private const string DoneClass = "gw-quadro-passo--feito";
        private const string NextClass = "gw-quadro-passo--agora";

        private static readonly Color DoneInk = new Color32(63, 106, 63, 255);
        private static readonly Color DoneFrame = new Color(63 / 255f, 106 / 255f, 63 / 255f, 0.45f);
        private static readonly Color NextInk = new Color32(138, 48, 48, 255);
        private static readonly Color LaterInk = new Color32(138, 132, 120, 255);
        private static readonly Color Pencil = new Color32(90, 85, 77, 255);
        private static readonly Color EmptySlot = new Color(40 / 255f, 36 / 255f, 30 / 255f, 0.5f);

        // HTML: a ficha grande em (34, 62) e as entregues em (234, 62 + k·132).
        private static readonly Rect MainSlot = new Rect(34, 62, 172, 244);
        private static readonly Rect[] PastSlots = { new Rect(234, 62, 172, 112), new Rect(234, 194, 172, 112) };

        [SerializeField] private UIDocument _document;

        [Tooltip("A face do quadro.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas (HTML: 880 × 680 com scale(2, 2)).")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        [Tooltip("\"ENCOMENDAS\"")]
        [SerializeField] private LocalizedString _title;

        [Tooltip("dea00a91, d6b3b827, caa6be7a, 87bb3d80: \"Medida\", \"Na mesa\", \"Embalada\", \"Instalada\"")]
        [SerializeField] private LocalizedString[] _steps = new LocalizedString[OrderBoardSheet.StepCount];

        [Tooltip("32174a11: \"por carta\"")]
        [SerializeField] private LocalizedString _byLetter;

        [Tooltip("ab5dcbe6: \"VIDRO PRONTO\"")]
        [SerializeField] private LocalizedString _glassReady;

        [Tooltip("quadro.espera: \"espera o azul\", na ordem az, rb, am, vd, cl.")]
        [SerializeField] private LocalizedString[] _waiting = new LocalizedString[5];

        [Tooltip("\"ENTREGUE\"")]
        [SerializeField] private LocalizedString _delivered;

        private PaperTexture _paperTexture;
        private OrderBoardPage _page = new OrderBoardPage(new OrderBoardSheet());

        public RenderTexture Texture => _paperTexture?.Texture;

        private void Awake()
        {
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, _sheet, CanvasWidth, CanvasHeight, _pixelRatio, "OrderBoardPaper");
        }

        // O painel é refeito quando o cômodo volta a ser ligado.
        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            if (root == null) return;
            root.Q("quadro").generateVisualContent += DrawEmptySlots;
            root.Q("quadro-ficha").generateVisualContent += DrawMainCard;
            Fill();
        }

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>Prende os papéis no quadro.</summary>
        public void Show(OrderBoardPage page)
        {
            _page = page;
            Fill();
        }

        /// <summary>O que se lê na ficha grande (testes), separado por "|"; vazio sem ficha.</summary>
        internal string MainText()
        {
            if (_page.Sheet.Order == null) return "";
            var parts = new List<string> { Text("quadro-cliente") };
            if (_page.Sheet.Guarded) parts.Add(Text(_page.Sheet.WaitingFor != null ? "quadro-espera" : "quadro-pronto"));
            else
                for (var i = 0; i < OrderBoardSheet.StepCount; i++)
                    parts.Add((_page.Sheet.Done[i] ? "+" : i == _page.Sheet.Next ? ">" : "-") + Text("quadro-passo-" + i));
            parts.Add(Text("quadro-lugar"));
            return string.Join("|", parts);
        }

        /// <summary>O que se lê numa entregue (testes): cliente, título e carimbo.</summary>
        internal string PastText(int index)
        {
            if (index >= _page.Past.Count) return "";
            var card = _document.rootVisualElement.Q("quadro-entregue-" + index);
            return card.Q<Label>("entregue-cliente").text + "|" + card.Q<Label>("entregue-titulo").text + "|"
                + card.Q<Label>("entregue-carimbo").text;
        }

        internal string Title => Text("quadro-titulo");

        private string Text(string label) => _document.rootVisualElement.Q<Label>(label).text;

        private void Fill()
        {
            var root = _document.rootVisualElement;
            if (root == null) return;
            var sheet = _page.Sheet;
            Set(root, "quadro-titulo", Localized(_title));

            var main = root.Q("quadro-ficha");
            main.EnableInClassList(EmptyClass, sheet.Order == null);
            main.EnableInClassList(GuardedClass, sheet.Guarded);
            Set(root, "quadro-cliente", _page.Client);
            Set(root, "quadro-lugar", sheet.ByLetter ? Localized(_byLetter) : _page.Place);
            for (var i = 0; i < OrderBoardSheet.StepCount; i++)
            {
                var step = root.Q<Label>("quadro-passo-" + i);
                step.text = Localized(_steps[i]);
                step.EnableInClassList(DoneClass, sheet.Done[i]);
                step.EnableInClassList(NextClass, i == sheet.Next);
            }

            var ready = root.Q<Label>("quadro-pronto");
            ready.text = Localized(_glassReady);
            ready.EnableInClassList(EmptyClass, !sheet.Guarded || sheet.WaitingFor != null);
            var waiting = root.Q("quadro-nota");
            waiting.EnableInClassList(EmptyClass, sheet.WaitingFor == null);
            var family = System.Array.IndexOf(GlassFlow.Families, sheet.WaitingFor);
            Set(root, "quadro-espera", family >= 0 ? Localized(_waiting[family]) : "");

            for (var i = 0; i < PastSlots.Length; i++)
            {
                var card = root.Q("quadro-entregue-" + i);
                var shown = i < _page.Past.Count;
                card.EnableInClassList(EmptyClass, !shown);
                if (!shown) continue;
                Set(card, "entregue-cliente", _page.Past[i].Client);
                Set(card, "entregue-titulo", _page.Past[i].Title);
                Set(card, "entregue-carimbo", Localized(_delivered));
            }
            root.Q("quadro").MarkDirtyRepaint();
            main.MarkDirtyRepaint();
        }

        private static void Set(VisualElement root, string label, string text) => root.Q<Label>(label).text = text;

        private static string Localized(LocalizedString text) => text == null || text.IsEmpty ? "" : text.GetLocalizedString();

        // HTML: i(x, y, w, h), o lugar tracejado onde falta ficha.
        private void DrawEmptySlots(MeshGenerationContext context)
        {
            var p = context.painter2D;
            p.strokeColor = EmptySlot;
            p.lineWidth = 3;
            if (_page.Sheet.Order == null) Dashed(p, MainSlot);
            for (var i = _page.Past.Count; i < PastSlots.Length; i++) Dashed(p, PastSlots[i]);
        }

        private static void Dashed(Painter2D p, Rect r)
        {
            var corners = new[]
            {
                new double2(r.xMin, r.yMin), new double2(r.xMax, r.yMin), new double2(r.xMax, r.yMax), new double2(r.xMin, r.yMax),
            };
            foreach (var dash in StrokeGeometry.Dashes(corners, true, 10, 8)) Stroke(p, dash, false);
        }

        private void DrawMainCard(MeshGenerationContext context)
        {
            var sheet = _page.Sheet;
            if (sheet.Order == null) return;
            var p = context.painter2D;
            for (var i = 0; i < OrderBoardSheet.StepCount; i++)
            {
                if (sheet.Guarded) DrawScribble(p, i);
                else DrawStepMark(p, i, 66 + i * 22);
            }
            DrawWindow(p);
        }

        // HTML: Ri(n, −w/2 + 18, −h/2 + 60 + s·22, w − 36 − (s % 3)·22, s + 2, 3, "#5a554d").
        private static void DrawScribble(Painter2D p, int line)
        {
            p.strokeColor = Pencil;
            p.lineWidth = 2;
            p.lineJoin = LineJoin.Round;
            var start = new double2(18, 60 + line * 22);
            foreach (var word in InkScribble.Line(start, MainSlot.width - 36 - line % 3 * 22, line + 2, 3)) Stroke(p, word, false);
        }

        // HTML: "✓ ", "▸ " e "○ " na frente do passo, e a moldura verde do que já foi feito. As fontes do jogo não têm os sinais.
        private void DrawStepMark(Painter2D p, int step, float baseline)
        {
            var y = baseline - 5;
            p.lineWidth = 2;
            if (_page.Sheet.Done[step])
            {
                p.strokeColor = DoneFrame;
                Stroke(p, new[]
                {
                    new double2(14, baseline - 15), new double2(MainSlot.width - 14, baseline - 15),
                    new double2(MainSlot.width - 14, baseline + 4), new double2(14, baseline + 4),
                }, true);
                p.strokeColor = DoneInk;
                Stroke(p, new[] { new double2(21, y), new double2(24.5, y + 4), new double2(31, y - 5) }, false);
                return;
            }
            if (step == _page.Sheet.Next)
            {
                p.fillColor = NextInk;
                p.BeginPath();
                p.MoveTo(new Vector2(22, y - 4.5f));
                p.LineTo(new Vector2(30, y));
                p.LineTo(new Vector2(22, y + 4.5f));
                p.ClosePath();
                p.Fill();
                return;
            }
            p.strokeColor = LaterInk;
            p.lineWidth = 1.2f;
            p.BeginPath();
            p.Arc(new Vector2(26, y), 4, 0, 360);
            p.Stroke();
        }

        // HTML: k = min(70/W, 80/H), centrada, a 105 px do pé da ficha.
        private void DrawWindow(Painter2D p)
        {
            var outline = _page.Silhouette;
            if (outline.Count < 3) return;
            var k = Mathf.Min(70 / _page.WindowSize.x, 80 / _page.WindowSize.y);
            var points = new double2[outline.Count];
            for (var i = 0; i < points.Length; i++)
                points[i] = new double2(MainSlot.width / 2 - _page.WindowSize.x * k / 2 + outline[i].x * k,
                    MainSlot.height - 105 + outline[i].y * k);
            p.strokeColor = Pencil;
            p.lineWidth = 2;
            Stroke(p, points, true);
        }

        private static void Stroke(Painter2D p, IReadOnlyList<double2> points, bool closed)
        {
            p.BeginPath();
            for (var i = 0; i < points.Count; i++)
            {
                var v = new Vector2((float)points[i].x, (float)points[i].y);
                if (i == 0) p.MoveTo(v);
                else p.LineTo(v);
            }
            if (closed) p.ClosePath();
            p.Stroke();
        }
    }
}
