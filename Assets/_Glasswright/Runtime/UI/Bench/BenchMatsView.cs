using System.Collections.Generic;
using Glasswright.Framework.Bench;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D08 · os tapetes de feltro dos montes (HTML: _desenharTapetes). O documento desenha numa textura do tamanho do
    /// canvas (1920 × 1080 px lógicos vezes a densidade), com uma cópia das <see cref="PanelSettings"/> do prefab
    /// apontada para ela; a mesa compõe essa camada por baixo das peças soltas, com a mesma inclinação. Cada tapete
    /// tem o feltro (cor do monte escurecida, desenho do monte, borda tracejada) e a aba com os pontos de pegar, o
    /// nome e a contagem.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchMatsView : MonoBehaviour, IBenchMats
    {
        private const float CanvasWidth = 1920, CanvasHeight = 1080;

        // HTML: _desenharTapetes, as cores e os traços.
        private static readonly Color Dark = new Color32(0x2A, 0x1F, 0x17, 255);
        private static readonly Color Shadow = new Color(0, 0, 0, .42f);
        private static readonly Color PatternDark = new Color(0, 0, 0, .20f);
        private static readonly Color Dash = new Color(1, 240 / 255f, 214 / 255f, .34f);
        private static readonly Color HandleEdge = new Color(1, 240 / 255f, 214 / 255f, .45f);
        private static readonly Color HandleEdgeHover = new Color(1, 226 / 255f, 160 / 255f, .95f);
        private static readonly Color Grip = new Color(1, 244 / 255f, 226 / 255f, .75f);

        [SerializeField] private UIDocument _document;

        [Tooltip("O trilho de montes: dá o nome de cada monte na língua do jogo (HTML: nomeMonte).")]
        [SerializeField] private BenchPilesView _piles;

        private PilesPanel _panel;

        private PanelSettings _settings;
        private RenderTexture _layer;
        private VisualElement _root;
        private readonly List<Mat> _mats = new List<Mat>();
        private readonly Dictionary<string, float> _labelWidths = new Dictionary<string, float>();
        private int _shown;
        private VisualElement _locator;
        private LocatorMarks _marks;

        private sealed class Mat
        {
            public VisualElement Element;
            public Label Name, Count;
            public MatView View;
        }

        /// <inheritdoc />
        public Texture Layer => _shown > 0 || (_marks != null && _marks.Any) ? _layer : null;

        /// <summary>O nome que a aba de um tapete mostra, para os testes.</summary>
        public string NameOn(string pileId)
        {
            for (var i = 0; i < _shown; i++)
                if (_mats[i].View.PileId == pileId)
                    return _mats[i].Name.text;
            return null;
        }

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            // A cópia aponta para a textura própria; o asset do prefab fica intacto.
            if (_document.panelSettings != null)
            {
                _settings = Instantiate(_document.panelSettings);
                _settings.name = "PanelSettings_BenchMats";
                _settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                _settings.clearColor = true;
                _settings.colorClearValue = Color.clear;
                // A textura vem antes de o documento usar a cópia: sem ela, o painel desenharia (e limparia) a tela.
                Target(1);
                _document.panelSettings = _settings;
            }
        }

        private void OnEnable() => _root = _document.rootVisualElement?.Q("mats-root");

        private void OnDestroy()
        {
            if (_settings != null) _settings.targetTexture = null;
            if (_layer != null)
            {
                _layer.Release();
                Destroy(_layer);
            }
            if (_settings != null) Destroy(_settings);
        }

        /// <inheritdoc />
        public void ShowLocator(LocatorMarks marks, float pixelRatio)
        {
            if (_root == null) OnEnable();
            if (_root == null || _settings == null) return;
            var on = marks != null && marks.Any;
            var was = _marks != null && _marks.Any;
            _marks = marks;
            if (!on && !was) return;
            if (on) Target(pixelRatio);
            if (_locator == null)
            {
                // Antes dos tapetes: o localizador fica por baixo deles (HTML: _desenharLocalizador, _desenharTapetes).
                _locator = new VisualElement { pickingMode = PickingMode.Ignore };
                _locator.style.position = Position.Absolute;
                _locator.style.left = 0;
                _locator.style.top = 0;
                _locator.style.width = CanvasWidth;
                _locator.style.height = CanvasHeight;
                _locator.generateVisualContent += DrawLocator;
                _root.Insert(0, _locator);
            }
            _locator.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            _locator.MarkDirtyRepaint();
        }

        // HTML: o brilho da última peça (arc, fill e stroke), depois a região (roundRect) ou o contorno do alvo (d6).
        private void DrawLocator(MeshGenerationContext ctx)
        {
            var m = _marks;
            if (m == null || !m.Any) return;
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            // D04 · HTML: o clarão do contato (pisca) vem antes das encaixadas que assentam e do localizador.
            foreach (var g in m.Glows)
                if (!g.Late)
                    DrawGlow(p, g);
            if (m.HasLast)
            {
                p.BeginPath();
                p.Arc(m.LastCenter, m.LastRadius, 0, 360);
                p.fillColor = m.LastFill;
                p.Fill();
                p.strokeColor = m.LastStroke;
                p.lineWidth = m.LastWidth;
                p.Stroke();
            }
            if (m.HasRegion)
            {
                p.fillColor = m.RegionFill;
                RoundRect(p, m.Region, m.RegionRadius);
                p.Fill();
                p.strokeColor = m.RegionStroke;
                p.lineWidth = m.RegionWidth;
                RoundRect(p, m.Region, m.RegionRadius);
                p.Stroke();
            }
            foreach (var (width, color) in m.OutlineLayers)
            {
                p.strokeColor = color;
                p.lineWidth = width;
                foreach (var line in m.Outline)
                {
                    if (line.Length < 2) continue;
                    p.BeginPath();
                    p.MoveTo(line[0]);
                    for (var k = 1; k < line.Length; k++) p.LineTo(line[k]);
                    if (m.OutlineClosed) p.ClosePath();
                    p.Stroke();
                }
            }
            foreach (var g in m.Glows)
                if (g.Late)
                    DrawGlow(p, g);
        }

        // D04 · HTML: d6 sobre o pathAlvo, com o preenchimento do clarão antes.
        private static void DrawGlow(Painter2D p, GlowOutline g)
        {
            if (g.Fill.a > 0 && g.Closed)
            {
                p.fillColor = g.Fill;
                p.BeginPath();
                foreach (var line in g.Lines)
                {
                    if (line.Length < 3) continue;
                    p.MoveTo(line[0]);
                    for (var k = 1; k < line.Length; k++) p.LineTo(line[k]);
                    p.ClosePath();
                }
                p.Fill(FillRule.NonZero);
            }
            foreach (var (width, color) in g.Layers)
            {
                p.strokeColor = color;
                p.lineWidth = width;
                foreach (var line in g.Lines)
                {
                    if (line.Length < 2) continue;
                    p.BeginPath();
                    p.MoveTo(line[0]);
                    for (var k = 1; k < line.Length; k++) p.LineTo(line[k]);
                    if (g.Closed) p.ClosePath();
                    p.Stroke();
                }
            }
        }

        /// <inheritdoc />
        public float LabelWidth(string pileId) => _labelWidths.TryGetValue(pileId, out var w) ? w : 0;

        /// <inheritdoc />
        public void ShowMats(IReadOnlyList<MatView> mats, PilesPanel piles, float pixelRatio)
        {
            _panel = piles;
            if (_root == null) OnEnable();
            if (_root == null || _settings == null) return;
            var count = mats?.Count ?? 0;
            if (count > 0) Target(pixelRatio);
            while (_mats.Count < count) _mats.Add(Create());
            for (var i = 0; i < _mats.Count; i++)
            {
                var m = _mats[i];
                var on = i < count;
                m.Element.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (!on) continue;
                var v = mats[i];
                var changed = !Same(m.View, v);
                m.View = v;
                Place(m);
                if (changed) m.Element.MarkDirtyRepaint();
            }
            _shown = count;
        }

        // A textura do canvas na densidade da mesa, refeita quando ela muda.
        private void Target(float pixelRatio)
        {
            int w = Mathf.RoundToInt(CanvasWidth * pixelRatio), h = Mathf.RoundToInt(CanvasHeight * pixelRatio);
            if (_layer != null && (_layer.width != w || _layer.height != h))
            {
                _settings.targetTexture = null;
                _layer.Release();
                Destroy(_layer);
                _layer = null;
            }
            if (_layer == null)
            {
                // sRGB: o UI Toolkit mistura em linear e grava em sRGB; a mesa lê em linear e volta ao sRGB.
                _layer = new RenderTexture(w, h, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.D24_UNorm_S8_UInt)
                {
                    name = "BenchMats",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
                _layer.Create();
                _settings.targetTexture = _layer;
            }
            _settings.scale = pixelRatio;
        }

        private Mat Create()
        {
            var m = new Mat { Element = new VisualElement { pickingMode = PickingMode.Ignore } };
            m.Element.AddToClassList("gw-tapete");
            m.Name = new Label { pickingMode = PickingMode.Ignore };
            m.Name.AddToClassList("gw-tapete__nome");
            m.Count = new Label { pickingMode = PickingMode.Ignore };
            m.Count.AddToClassList("gw-tapete__n");
            m.Element.Add(m.Name);
            m.Element.Add(m.Count);
            m.Element.generateVisualContent += ctx => Draw(ctx, m);
            _root.Add(m.Element);
            return m;
        }

        // O elemento cobre o tapete e a aba (com a folga da sombra); o desenho é relativo ao canto dele.
        private void Place(Mat m)
        {
            var v = m.View;
            var box = Bounds(v);
            var s = m.Element.style;
            s.left = box.x;
            s.top = box.y;
            s.width = box.width;
            s.height = box.height;

            // HTML: o nome em alca.x + 28 e o corte em alca.w − 30; a contagem à direita em alca.w − 10.
            var name = _piles != null && _panel != null ? _piles.DisplayName(_panel, v.PileId) : "";
            if (m.Name.text != name) m.Name.text = name;
            var count = v.Count.ToString();
            if (m.Count.text != count) m.Count.text = count;
            var hx = v.Handle.x - box.x;
            var hy = v.Handle.y - box.y + 1;
            m.Name.style.left = hx + 28;
            m.Name.style.top = hy;
            m.Name.style.height = v.Handle.height;
            m.Name.style.width = Mathf.Max(0, v.Handle.width - 30 - 28);
            m.Count.style.left = hx;
            m.Count.style.top = hy;
            m.Count.style.height = v.Handle.height;
            m.Count.style.width = Mathf.Max(0, v.Handle.width - 10);

            // HTML: _largAlca, a largura do nome sem corte, em px da tela.
            var size = m.Name.MeasureTextSize(name, 0, VisualElement.MeasureMode.Undefined, 0,
                VisualElement.MeasureMode.Undefined);
            if (size.x > 0) _labelWidths[v.PileId ?? ""] = size.x;
        }

        private static Rect Bounds(MatView v)
        {
            // A sombra: blur 14 e 5 para baixo.
            const float pad = 16;
            var xMin = Mathf.Min(v.Body.xMin, v.Handle.xMin) - pad;
            var yMin = Mathf.Min(v.Body.yMin, v.Handle.yMin) - pad;
            var xMax = Mathf.Max(v.Body.xMax, v.Handle.xMax) + pad;
            var yMax = Mathf.Max(v.Body.yMax, v.Handle.yMax + 6) + pad + 5;
            return Rect.MinMaxRect(Mathf.Floor(xMin), Mathf.Floor(yMin), Mathf.Ceil(xMax), Mathf.Ceil(yMax));
        }

        private static bool Same(MatView a, MatView b) =>
            a.Body == b.Body && a.Handle == b.Handle && a.Zoom == b.Zoom && a.Swatch == b.Swatch &&
            a.Pattern == b.Pattern && a.Count == b.Count && a.Hover == b.Hover && a.PileId == b.PileId;

        private static void Draw(MeshGenerationContext ctx, Mat m)
        {
            var v = m.View;
            var box = Bounds(v);
            var o = box.position;
            var z = Mathf.Max(.01f, v.Zoom);
            var body = new Rect(v.Body.position - o, v.Body.size);
            var swatch = ColorOf(v.Swatch);
            var p = ctx.painter2D;

            // A sombra (HTML: rgba(0,0,0,.42), blur 14, 5 para baixo), em camadas que se alargam.
            for (var i = 0; i < 6; i++)
            {
                var grow = 1 + i * 2.2f;
                var a = Shadow.a * .16f * (1 - i / 6f);
                p.fillColor = new Color(0, 0, 0, a);
                RoundRect(p, Grow(new Rect(body.x, body.y + 5, body.width, body.height), grow), 14 * z + grow);
                p.Fill();
            }

            // O feltro: a cor do monte meio a meio com #2A1F17 (HTML: rr(cor, "#2A1F17", .5)).
            p.fillColor = Mix(swatch, Dark, .5f);
            RoundRect(p, body, 14 * z);
            p.Fill();
            Pattern(p, body, v.Pattern, z, 14 * z);

            // A borda tracejada por dentro (HTML: inset 7, r9, [7,6], 1,6).
            p.strokeColor = Dash;
            p.lineWidth = 1.6f * z;
            Dashes.RoundRect(p, new Rect(body.x + 7 * z, body.y + 7 * z, body.width - 14 * z, body.height - 14 * z),
                9 * z, 7 * z, 6 * z);

            // A aba (HTML: roundRect(l.x, l.y, l.w, l.h + 6/r, [9/r, 9/r, 0, 0])).
            var h = new Rect(v.Handle.x - o.x, v.Handle.y - o.y, v.Handle.width, v.Handle.height + 6);
            p.fillColor = Mix(swatch, Dark, v.Hover ? .12f : .25f);
            TopRoundRect(p, h, 9);
            p.Fill();
            p.strokeColor = v.Hover ? HandleEdgeHover : HandleEdge;
            p.lineWidth = v.Hover ? 2 : 1.2f;
            TopRoundRect(p, h, 9);
            p.Stroke();

            // Os pontos de pegar: 3 × 2, raio 1,6.
            p.fillColor = Grip;
            for (var b = 0; b < 3; b++)
            for (var y = 0; y < 2; y++)
            {
                p.BeginPath();
                p.Arc(new Vector2(h.x + 12 + y * 6, h.y + v.Handle.height / 2 + (b - 1) * 6), 1.6f, 0, 360);
                p.Fill();
            }
        }

        // HTML: Nc(padrao), a peça de 14 × 14 repetida a partir do canto do tapete, com o preto a 20% e traço 3, cortada
        // pelo tapete arredondado (aqui, cortada no retângulo recuado dos cantos, onde o desenho não passa da borda).
        private static void Pattern(Painter2D p, Rect body, int pattern, float z, float radius)
        {
            var kind = ((pattern % 8) + 8) % 8;
            if (kind == 7) return;
            var a = 14 * z;
            p.fillColor = PatternDark;
            p.strokeColor = PatternDark;
            p.lineWidth = 3 * z;
            p.lineCap = LineCap.Butt;
            int cols = Mathf.CeilToInt(body.width / a), rows = Mathf.CeilToInt(body.height / a);
            for (var r = 0; r < rows; r++)
            for (var c = 0; c < cols; c++)
            {
                var x = body.x + c * a;
                var y = body.y + r * a;
                switch (kind)
                {
                    case 0:
                        Line(p, body, radius, x - 2 * z, y + a + 2 * z, x + a + 2 * z, y - 2 * z);
                        break;
                    case 1:
                        Dot(p, body, radius, new Vector2(x + a / 2, y + a / 2), 2.4f * z);
                        break;
                    case 2:
                        Box(p, body, radius, x, y + a / 2 - 1.5f * z, a, 3 * z);
                        break;
                    case 3:
                        Box(p, body, radius, x + a / 2 - 1.5f * z, y, 3 * z, a);
                        break;
                    case 4:
                        Box(p, body, radius, x, y, a, 2 * z);
                        Box(p, body, radius, x, y, 2 * z, a);
                        break;
                    case 5:
                        Box(p, body, radius, x, y, a / 2, a / 2);
                        Box(p, body, radius, x + a / 2, y + a / 2, a / 2, a / 2);
                        break;
                    case 6:
                        Line(p, body, radius, x - 2 * z, y - 2 * z, x + a + 2 * z, y + a + 2 * z);
                        break;
                }
            }
        }

        // O recorte do desenho pelo tapete: o que sai do retângulo é aparado; nos cantos, fica fora o que passa do arco.
        private static void Box(Painter2D p, Rect body, float radius, float x, float y, float w, float h)
        {
            var r = Rect.MinMaxRect(Mathf.Max(x, body.xMin), Mathf.Max(y, body.yMin), Mathf.Min(x + w, body.xMax),
                Mathf.Min(y + h, body.yMax));
            if (r.width <= 0 || r.height <= 0 || !Inside(body, radius, r.center)) return;
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin, r.yMin));
            p.LineTo(new Vector2(r.xMax, r.yMin));
            p.LineTo(new Vector2(r.xMax, r.yMax));
            p.LineTo(new Vector2(r.xMin, r.yMax));
            p.ClosePath();
            p.Fill();
        }

        private static void Dot(Painter2D p, Rect body, float radius, Vector2 at, float r)
        {
            if (!Inside(body, radius, at)) return;
            p.BeginPath();
            p.Arc(at, r, 0, 360);
            p.Fill();
        }

        // Uma listra diagonal aparada pelo retângulo do tapete (Liang–Barsky) e, nos cantos, pelo arco.
        private static void Line(Painter2D p, Rect body, float radius, float x0, float y0, float x1, float y1)
        {
            float t0 = 0, t1 = 1, dx = x1 - x0, dy = y1 - y0;
            if (!Clip(-dx, x0 - body.xMin, ref t0, ref t1) || !Clip(dx, body.xMax - x0, ref t0, ref t1) ||
                !Clip(-dy, y0 - body.yMin, ref t0, ref t1) || !Clip(dy, body.yMax - y0, ref t0, ref t1)) return;
            var a = new Vector2(x0 + t0 * dx, y0 + t0 * dy);
            var b = new Vector2(x0 + t1 * dx, y0 + t1 * dy);
            // Nos cantos, encurta até o arco.
            for (var i = 0; i < 8 && !Inside(body, radius, a); i++) a = Vector2.Lerp(a, b, .25f);
            for (var i = 0; i < 8 && !Inside(body, radius, b); i++) b = Vector2.Lerp(b, a, .25f);
            if (!Inside(body, radius, a) || !Inside(body, radius, b)) return;
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.Stroke();
        }

        private static bool Clip(float q, float r, ref float t0, ref float t1)
        {
            if (Mathf.Approximately(q, 0)) return r >= 0;
            var t = r / q;
            if (q < 0)
            {
                if (t > t1) return false;
                if (t > t0) t0 = t;
            }
            else
            {
                if (t < t0) return false;
                if (t < t1) t1 = t;
            }
            return true;
        }

        private static bool Inside(Rect body, float radius, Vector2 q)
        {
            var cx = Mathf.Clamp(q.x, body.xMin + radius, body.xMax - radius);
            var cy = Mathf.Clamp(q.y, body.yMin + radius, body.yMax - radius);
            return (q - new Vector2(cx, cy)).sqrMagnitude <= radius * radius + .01f;
        }

        private static Rect Grow(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2, r.height + by * 2);

        private static void RoundRect(Painter2D p, Rect r, float radius)
        {
            radius = Mathf.Min(radius, r.width / 2, r.height / 2);
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin + radius, r.yMin));
            p.LineTo(new Vector2(r.xMax - radius, r.yMin));
            p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMin + radius), radius);
            p.LineTo(new Vector2(r.xMax, r.yMax - radius));
            p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMax - radius, r.yMax), radius);
            p.LineTo(new Vector2(r.xMin + radius, r.yMax));
            p.ArcTo(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMax - radius), radius);
            p.LineTo(new Vector2(r.xMin, r.yMin + radius));
            p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin + radius, r.yMin), radius);
            p.ClosePath();
        }

        private static void TopRoundRect(Painter2D p, Rect r, float radius)
        {
            radius = Mathf.Min(radius, r.width / 2, r.height);
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin, r.yMax));
            p.LineTo(new Vector2(r.xMin, r.yMin + radius));
            p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMin + radius, r.yMin), radius);
            p.LineTo(new Vector2(r.xMax - radius, r.yMin));
            p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMin + radius), radius);
            p.LineTo(new Vector2(r.xMax, r.yMax));
            p.ClosePath();
        }

        // HTML: rr, a mistura canal a canal com Math.round.
        private static Color Mix(Color a, Color b, float t)
        {
            Color32 x = a, y = b;
            byte Ch(byte u, byte w) => (byte)Mathf.Floor(u + (w - u) * t + .5f);
            return new Color32(Ch(x.r, y.r), Ch(x.g, y.g), Ch(x.b, y.b), 255);
        }

        private static Color ColorOf(string hex) =>
            ColorUtility.TryParseHtmlString(hex, out var c) ? c : new Color32(0x8A, 0x7A, 0x66, 255);
    }
}
