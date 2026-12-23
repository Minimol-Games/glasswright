using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C11 · as duas faces do postal da Ada na mesa do correio: a Sainte-Chapelle na frente e, no verso, o texto da Ada,
    /// o endereço, o selo verde de meio penny e o carimbo de Paris. Cada face é um painel de UI Toolkit de 480 × 300
    /// desenhado numa textura (o HTML desenha em 960 × 600). HTML: drawPostal, GWselo(…, true, "ada"), Ri.
    /// </summary>
    public sealed class PostcardPaperView : MonoBehaviour
    {
        internal const int CanvasWidth = 480;
        internal const int CanvasHeight = 300;

        // HTML: drawPostal, as cores da frente.
        private static readonly Color Stone = new Color(127 / 255f, 122 / 255f, 113 / 255f);
        private static readonly Color Frame = new Color(169 / 255f, 163 / 255f, 152 / 255f);
        private static readonly Color Rose = new Color(214 / 255f, 208 / 255f, 195 / 255f);
        private static readonly Color Lancet = new Color(201 / 255f, 194 / 255f, 179 / 255f);

        // HTML: a linha do meio #6A655E e os rabiscos do endereço em Ah (#3C3833).
        private static readonly Color MidLine = new Color(106 / 255f, 101 / 255f, 94 / 255f);
        private static readonly Color Ink = new Color(60 / 255f, 56 / 255f, 51 / 255f);

        // HTML: GWselo, o picote #F5ECD6, a moldura rgba(255,244,214,.7) e o carimbo rgba(70,46,40,.72).
        private static readonly Color StampPerforation = new Color(245 / 255f, 236 / 255f, 214 / 255f);
        private static readonly Color StampFrame = new Color(1f, 244 / 255f, 214 / 255f, 0.7f);
        private static readonly Color PostmarkInk = new Color(70 / 255f, 46 / 255f, 40 / 255f, 0.72f);

        // HTML: wrapTxt(e, txt, t·0,58 − 44) e ls.slice(0, 11).
        internal const float TextWidth = CanvasWidth * 0.58f - 44;
        internal const int MaxLines = 11;

        [Tooltip("O documento da frente (PostcardFront.uxml).")]
        [SerializeField] private UIDocument _frontDocument;

        [Tooltip("O documento do verso (PostcardBack.uxml).")]
        [SerializeField] private UIDocument _backDocument;

        [Tooltip("A face da frente, virada para cima com o postal fechado.")]
        [SerializeField] private Renderer _front;

        [Tooltip("A face do verso, por baixo; fica para cima quando o postal vira.")]
        [SerializeField] private Renderer _back;

        [Tooltip("Pixels da textura por pixel do canvas do HTML (o HTML usa 2, para ler de perto).")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        private PaperTexture _frontTexture;
        private PaperTexture _backTexture;
        private VisualElement _text;
        private Label _measure;
        private Label[] _lines = new Label[0];
        private Label _workshop;
        private Label _postage;
        private Label _postmarkPlace;
        private Label _postmarkTime;
        private Label _postmarkDate;
        private string _pendingText = "";
        private string _pendingWorkshop = "";
        private string _pendingPostage = "";
        private string _pendingPostmark = "";

        /// <summary>O texto da Ada no verso.</summary>
        public string Text => _pendingText;

        /// <summary>As linhas escritas no verso, depois de quebrar e cortar em 11 (HTML: ls.slice(0, 11)).</summary>
        public string[] Lines { get; private set; } = new string[0];

        /// <summary>As três linhas do carimbo, separadas por "|" (HTML: GWcarimbo("ada") dividido em " · ").</summary>
        public string PostmarkText => _postmarkPlace == null ? "" : _postmarkPlace.text + "|" + _postmarkTime.text + "|" + _postmarkDate.text;

        public RenderTexture FrontTexture => _frontTexture?.Texture;

        public RenderTexture BackTexture => _backTexture?.Texture;

        private void Awake()
        {
            _frontTexture = new PaperTexture(_frontDocument, _front, CanvasWidth, CanvasHeight, _pixelRatio, "PostcardFront");
            _backTexture = new PaperTexture(_backDocument, _back, CanvasWidth, CanvasHeight, _pixelRatio, "PostcardBack");
        }

        private void OnEnable()
        {
            var front = _frontDocument.rootVisualElement.Q("postal-frente");
            if (front != null) front.generateVisualContent += DrawFront;
            var back = _backDocument.rootVisualElement;
            var verso = back.Q("postal-verso");
            if (verso != null) verso.generateVisualContent += DrawBack;
            _text = back.Q("postal-texto");
            _measure = back.Q<Label>("postal-medida");
            _lines = _text?.Query<Label>(className: "gw-postal-linha").Where(l => l != _measure).ToList().ToArray() ?? new Label[0];
            _measure?.RegisterCallback<GeometryChangedEvent>(OnMeasureLayout);
            _workshop = back.Q<Label>("postal-oficina");
            _postage = back.Q<Label>("postal-porte");
            _postmarkPlace = back.Q<Label>("postal-carimbo-lugar");
            _postmarkTime = back.Q<Label>("postal-carimbo-hora");
            _postmarkDate = back.Q<Label>("postal-carimbo-data");
            var stamp = back.Q("postal-selo");
            if (stamp != null) stamp.generateVisualContent += DrawStamp;
            var postmark = back.Q("postal-carimbo");
            if (postmark != null) postmark.generateVisualContent += DrawPostmark;
            Fill();
        }

        private void OnDisable() => _measure?.UnregisterCallback<GeometryChangedEvent>(OnMeasureLayout);

        // A fonte da medida só vale depois do primeiro layout.
        private void OnMeasureLayout(GeometryChangedEvent e) => Fill();

        private void OnDestroy()
        {
            _frontTexture?.Release();
            _backTexture?.Release();
        }

        /// <summary>
        /// Escreve o verso: o texto da Ada, "Oficina de vitrais", o porte e o carimbo "PARIS · DÉPART · data".
        /// HTML: drawPostal(…, back) com NV.ftue("postal.texto") e GWcarimbo("ada").
        /// </summary>
        public void Write(string text, string workshop, string postage, string postmark)
        {
            _pendingText = text ?? "";
            _pendingWorkshop = workshop ?? "";
            _pendingPostage = postage ?? "";
            _pendingPostmark = postmark ?? "";
            Fill();
        }

        private void Fill()
        {
            if (_text == null) return;
            Lines = Wrap(_pendingText);
            for (var k = 0; k < _lines.Length; k++) _lines[k].text = k < Lines.Length ? Lines[k] : "";
            _workshop.text = _pendingWorkshop;
            _postage.text = _pendingPostage;
            // O carimbo em três linhas; o lugar perde o "-ON-SEA" (HTML: GWselo).
            var parts = _pendingPostmark.Split(new[] { " \u00B7 " }, System.StringSplitOptions.None);
            _postmarkPlace.text = parts.Length > 0 ? parts[0].Replace("-ON-SEA", "") : "";
            _postmarkTime.text = parts.Length > 1 ? parts[1] : "";
            _postmarkDate.text = parts.Length > 2 ? parts[2] : "";
        }

        /// <summary>Quebra o texto por palavras na largura do HTML. HTML: wrapTxt, cortado em 11 linhas.</summary>
        private string[] Wrap(string text)
        {
            var lines = new System.Collections.Generic.List<string>();
            foreach (var paragraph in text.Split('\n'))
            {
                var line = "";
                foreach (var word in paragraph.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    var next = line.Length > 0 ? line + " " + word : word;
                    if (line.Length > 0 && Width(next) > TextWidth)
                    {
                        lines.Add(line);
                        line = word;
                    }
                    else line = next;
                }
                lines.Add(line);
                lines.Add("");
            }
            lines.RemoveAt(lines.Count - 1);
            if (lines.Count > MaxLines) lines.RemoveRange(MaxLines, lines.Count - MaxLines);
            return lines.ToArray();
        }

        private float Width(string text) =>
            _measure.MeasureTextSize(text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;

        // HTML: drawPostal(e, 480, 300, false): moldura, fachada, duas torres, rosácea com 8 raios e três lancetas.
        private static void DrawFront(MeshGenerationContext ctx)
        {
            const float t = CanvasWidth, i = CanvasHeight;
            var p = ctx.painter2D;
            p.fillColor = Frame;
            Rect(p, new Rect(14, 14, t - 28, i - 28));
            p.fillColor = Stone;
            Polygon(p, new Vector2(150, i - 14), new Vector2(150, 110), new Vector2(t / 2, 40),
                new Vector2(t - 150, 110), new Vector2(t - 150, i - 14));
            foreach (var k in new[] { -1, 1 })
            {
                var x = t / 2 + k * 120;
                Rect(p, new Rect(x - 14, 60, 28, i - 74));
                Polygon(p, new Vector2(x - 18, 64), new Vector2(x, 20), new Vector2(x + 18, 64));
            }
            var centre = new Vector2(t / 2, 128);
            p.fillColor = Rose;
            p.BeginPath();
            p.Arc(centre, 40, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
            p.strokeColor = Stone;
            p.lineWidth = 3;
            for (var k = 0; k < 8; k++)
            {
                p.BeginPath();
                p.MoveTo(centre);
                p.LineTo(centre + new Vector2(Mathf.Cos(k * 0.785f), Mathf.Sin(k * 0.785f)) * 40);
                p.Stroke();
            }
            p.fillColor = Lancet;
            for (var k = 0; k < 3; k++) Rect(p, new Rect(t / 2 - 60 + k * 44, 186, 32, 70));
        }

        // HTML: a linha do meio em x = t·0,58 e os três rabiscos do endereço, Ri(e, t·0,58 + 22, 150 + s·40, 150, s + 3, 3).
        private static void DrawBack(MeshGenerationContext ctx)
        {
            const float t = CanvasWidth, i = CanvasHeight;
            var p = ctx.painter2D;
            p.strokeColor = MidLine;
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(new Vector2(t * 0.58f, 30));
            p.LineTo(new Vector2(t * 0.58f, i - 30));
            p.Stroke();
            for (var s = 0; s < 3; s++) Scribble(p, t * 0.58f + 22, 150 + s * 40, 150, s + 3, 3, Ink);
        }

        /// <summary>
        /// Uma linha de escrita à mão, com o mesmo gerador do HTML (LCG 9301/49297/233280). HTML: Ri(n, e, t, i, s, r, a).
        /// </summary>
        private static void Scribble(Painter2D p, float x, float y, float width, int seed, float amplitude, Color color)
        {
            p.strokeColor = color;
            p.lineWidth = 2;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            double o = seed * 9301 + 49297;
            double Next() => (o = (o * 9301 + 49297) % 233280) / 233280;
            var c = x;
            p.MoveTo(new Vector2(c, y));
            while (c < x + width)
            {
                var h = 5 + (float)Next() * 7;
                if (Next() < 0.13)
                {
                    c += 12;
                    p.MoveTo(new Vector2(c, y));
                    continue;
                }
                c += h;
                p.LineTo(new Vector2(Mathf.Min(c, x + width), y + ((float)Next() - 0.5f) * amplitude * 2));
            }
            p.Stroke();
        }

        // HTML: GWselo, picote [3, 4] de 3 px em (1,5; 1,5; 53; 65) e moldura de 1,5 px em (7; 7; 42; 54).
        private static void DrawStamp(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = StampPerforation;
            p.lineWidth = 3;
            p.BeginPath();
            Dashed(p, new Rect(1.5f, 1.5f, 53, 65), 3, 4);
            p.Stroke();
            p.strokeColor = StampFrame;
            p.lineWidth = 1.5f;
            p.BeginPath();
            var r = new Rect(7, 7, 42, 54);
            p.MoveTo(r.min);
            p.LineTo(new Vector2(r.xMax, r.yMin));
            p.LineTo(r.max);
            p.LineTo(new Vector2(r.xMin, r.yMax));
            p.ClosePath();
            p.Stroke();
        }

        // HTML: c.arc(0, 0, 40) e c.arc(0, 0, 33), traço de 2,5 px.
        private static void DrawPostmark(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = PostmarkInk;
            p.lineWidth = 2.5f;
            foreach (var radius in new[] { 40f, 33f })
            {
                p.BeginPath();
                p.Arc(new Vector2(40, 40), radius, Angle.Degrees(0), Angle.Degrees(360));
                p.Stroke();
            }
        }

        // Um retângulo tracejado como o setLineDash do canvas.
        private static void Dashed(Painter2D p, Rect r, float on, float off)
        {
            var corners = new[] { r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax), r.min };
            var cycle = on + off;
            var phase = 0f;
            for (var k = 0; k < 4; k++)
            {
                var a = corners[k];
                var b = corners[k + 1];
                var len = Vector2.Distance(a, b);
                var dir = (b - a) / len;
                var d = 0f;
                while (d < len)
                {
                    var inDash = phase < on;
                    var step = Mathf.Min(len - d, inDash ? on - phase : cycle - phase);
                    if (inDash)
                    {
                        p.MoveTo(a + dir * d);
                        p.LineTo(a + dir * (d + step));
                    }
                    d += step;
                    phase = (phase + step) % cycle;
                }
            }
        }

        private static void Rect(Painter2D p, Rect r) =>
            Polygon(p, r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax));

        private static void Polygon(Painter2D p, params Vector2[] points)
        {
            p.BeginPath();
            p.MoveTo(points[0]);
            for (var k = 1; k < points.Length; k++) p.LineTo(points[k]);
            p.ClosePath();
            p.Fill();
        }
    }
}
