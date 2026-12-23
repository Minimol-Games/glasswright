using Glasswright.Core.House;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C11 · o papel da carta aberta na mesa do correio: um painel de UI Toolkit de 680 × 918 (o canvas LC do HTML)
    /// desenhado numa textura que vai na face de cima da folha. O corpo encolhe de 2 em 2 até caber acima da
    /// assinatura, como no HTML. HTML: drawLetter (L, mailLetter), GWmao, wrapTxt.
    /// </summary>
    public sealed class LetterPaperView : MonoBehaviour
    {
        // HTML: o canvas LC = en(680, 918).
        internal const int CanvasWidth = 680;
        internal const int CanvasHeight = 918;

        // HTML: fs começa em 36 e desce de 2 em 2 até 22; GWmao(fs) = Caveat a fs × 1,3; linha vazia vale fs × 0,5.
        internal const int BodyStart = 36;
        internal const int BodyFloor = 22;
        private const float HandScale = 1.3f;

        // HTML: o corpo cabe se y + altura < H − max(190, ficha + 150); a assinatura vai em
        // min(H − max(96, ficha + 70), y + 60) (linha de base). Sem ficha, a altura dela é 0.
        private const float BodyReserve = 190;
        private const float BodyReserveOverCard = 150;
        private const float SignatureReserve = 96;
        private const float SignatureReserveOverCard = 70;
        private const float SignatureGap = 60;

        // HTML: NV.fichaLetter, as linhas de ficha a cada 34 px desde y + 46, e o clipe de arame #8D939B de 3,2 px.
        private static readonly Color CardRule = new Color(120 / 255f, 150 / 255f, 180 / 255f, 0.22f);
        private static readonly Color CardDash = new Color(90 / 255f, 70 / 255f, 48 / 255f, 0.35f);
        private static readonly Color ClipWire = new Color(141 / 255f, 147 / 255f, 155 / 255f);

        // HTML: GWselo, o picote #F5ECD6 e a moldura rgba(255,244,214,.7); o carimbo rgba(70,46,40,.72).
        private static readonly Color StampPerforation = new Color(245 / 255f, 236 / 255f, 214 / 255f);
        private static readonly Color StampFrame = new Color(1f, 244 / 255f, 214 / 255f, 0.7f);
        private static readonly Color PostmarkInk = new Color(70 / 255f, 46 / 255f, 40 / 255f, 0.72f);
        private const float StampScale = 0.8f;

        // HTML: drawLetter, a fonte do local desce de 24 a 17 enquanto W − 44 − largura < W · 0,31.
        private const int PlaceStart = 24;
        private const int PlaceFloor = 17;
        private const float PlaceMaxWidth = CanvasWidth - 44 - CanvasWidth * 0.31f;

        // Da linha de base ao topo da caixa do Label, para a Caveat a 47 px (medido no Editor).
        private const float SignatureAscent = 38;

        [SerializeField] private UIDocument _document;

        [Tooltip("A face de cima da folha aberta, que recebe a textura do papel.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas do HTML (2 deixa o texto nítido de perto).")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        private PanelSettings _settings;
        private RenderTexture _texture;
        private VisualElement _paper;
        private Label _place;
        private Label _greeting;
        private VisualElement _body;
        private Label _signature;
        private Label _time;
        private string _pendingTime = "";
        private VisualElement _card;
        private Label _cardLine1;
        private Label _cardLine2;
        private VisualElement _cardGlass;
        private Label _cardGlassTitle;
        private Label _cardGlassNote;
        private VisualElement _cardColumns;
        private LetterCard _pendingCard;
        private Label _postmarkPlace;
        private Label _postmarkTime;
        private Label _postmarkDate;
        private string _pendingPostmark = "";
        private int _placeSize = PlaceStart;
        private float _cardHeight;
        private string[] _paragraphs = new string[0];
        private MaterialPropertyBlock _block;
        private string _pendingPlace = "";
        private string _pendingGreeting = "";
        private string _pendingSignature = "";
        private bool _thanks;

        /// <summary>O corpo atual do texto (fs do HTML), depois de encolher para caber.</summary>
        public int BodySize { get; private set; } = BodyStart;

        /// <summary>A textura com o papel desenhado.</summary>
        public RenderTexture Texture => _texture;

        public string PlaceText => _place?.text;

        public string GreetingText => _greeting?.text;

        public string SignatureText => _signature?.text;

        /// <summary>O tempo explicado no pé do agradecimento (HTML: GWagr[eid].tempo).</summary>
        public string TimeText => _time?.text;

        /// <summary>A ficha mostrada (HTML: NV.fichaLetter); nula fora da carta de encomenda.</summary>
        public LetterCard Card => _pendingCard;

        /// <summary>Os textos da ficha na tela, para os testes: linhas, título, nota e cada coluna.</summary>
        public string CardText => _card == null || _pendingCard == null ? "" : string.Join("|", CardTexts());

        /// <summary>As três linhas do carimbo, separadas por "|" (HTML: GWcarimbo dividido em " · ").</summary>
        public string PostmarkText => _postmarkPlace == null ? "" : _postmarkPlace.text + "|" + _postmarkTime.text + "|" + _postmarkDate.text;

        /// <summary>O corpo atual da fonte do local, depois de encolher para não entrar no selo.</summary>
        public int PlaceSize => _placeSize;

        /// <summary>Os parágrafos do corpo, na ordem.</summary>
        public string[] Paragraphs => _paragraphs;

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null) return;
            // A cópia aponta para a textura própria; o asset do prefab fica intacto.
            _settings = Instantiate(_document.panelSettings);
            _settings.name = "PanelSettings_LetterPaper";
            _settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            _settings.scale = _pixelRatio;
            _settings.clearColor = true;
            _settings.colorClearValue = Color.clear;
            // sRGB: o UI Toolkit mistura em linear e grava em sRGB, como na mesa (BenchMatsView).
            _texture = new RenderTexture(Mathf.RoundToInt(CanvasWidth * _pixelRatio),
                Mathf.RoundToInt(CanvasHeight * _pixelRatio), GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.D24_UNorm_S8_UInt)
            {
                name = "LetterPaper",
                filterMode = FilterMode.Trilinear,
                useMipMap = true,
                autoGenerateMips = true,
            };
            _texture.Create();
            _settings.targetTexture = _texture;
            _document.panelSettings = _settings;
            if (_sheet != null)
            {
                _block = new MaterialPropertyBlock();
                _sheet.GetPropertyBlock(_block);
                _block.SetTexture("_BaseMap", _texture);
                _sheet.SetPropertyBlock(_block);
            }
        }

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            _paper = root.Q("carta");
            _place = root.Q<Label>("carta-local");
            _greeting = root.Q<Label>("carta-saudacao");
            _body = root.Q("carta-corpo");
            _signature = root.Q<Label>("carta-assinatura");
            _time = root.Q<Label>("carta-tempo");
            _card = root.Q("carta-ficha");
            _cardLine1 = root.Q<Label>("carta-ficha-linha1");
            _cardLine2 = root.Q<Label>("carta-ficha-linha2");
            _cardGlass = root.Q("carta-ficha-vidro");
            _cardGlassTitle = root.Q<Label>("carta-ficha-vidro-titulo");
            _cardGlassNote = root.Q<Label>("carta-ficha-vidro-nota");
            _cardColumns = root.Q("carta-ficha-vidro-colunas");
            _postmarkPlace = root.Q<Label>("carta-carimbo-lugar");
            _postmarkTime = root.Q<Label>("carta-carimbo-hora");
            _postmarkDate = root.Q<Label>("carta-carimbo-data");
            var stamp = root.Q("carta-selo");
            if (stamp != null) stamp.generateVisualContent += DrawStamp;
            var postmark = root.Q("carta-carimbo");
            if (postmark != null) postmark.generateVisualContent += DrawPostmark;
            _place?.RegisterCallback<GeometryChangedEvent>(OnPlaceLayout);
            if (_card != null)
            {
                _card.generateVisualContent += DrawCardRules;
                _card.RegisterCallback<GeometryChangedEvent>(OnCardLayout);
                _cardGlass.generateVisualContent += DrawGlassDash;
                root.Q("carta-ficha-clipe").generateVisualContent += DrawClip;
            }
            _body?.RegisterCallback<GeometryChangedEvent>(OnBodyLayout);
            if (_paragraphs.Length > 0) Fill();
        }

        private void OnDisable()
        {
            _body?.UnregisterCallback<GeometryChangedEvent>(OnBodyLayout);
            _card?.UnregisterCallback<GeometryChangedEvent>(OnCardLayout);
            _place?.UnregisterCallback<GeometryChangedEvent>(OnPlaceLayout);
        }

        private void OnDestroy()
        {
            if (_settings != null) _settings.targetTexture = null;
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
            if (_settings != null) Destroy(_settings);
        }

        /// <summary>
        /// Escreve a carta: local e data no alto à direita, saudação, corpo (parágrafos separados por "\n") e "— "
        /// assinatura. HTML: drawLetter com L = mailLetter(it).
        /// </summary>
        public void Show(string place, string greeting, string body, string signature, bool thanks = false,
            string time = "", LetterCard card = null, string postmark = "")
        {
            _pendingPostmark = postmark ?? "";
            _pendingCard = card;
            _pendingTime = time ?? "";
            _paragraphs = string.IsNullOrEmpty(body) ? new string[0] : body.Split('\n');
            _pendingPlace = place ?? "";
            _pendingGreeting = greeting ?? "";
            _pendingSignature = string.IsNullOrEmpty(signature) ? "" : "— " + signature;
            _thanks = thanks;
            if (_body != null) Fill();
        }

        private void Fill()
        {
            _paper.EnableInClassList("gw-carta--agradecimento", _thanks);
            _place.text = _pendingPlace;
            _placeSize = PlaceStart;
            _place.style.fontSize = PlaceStart;
            FillPostmark();
            _greeting.text = _pendingGreeting;
            _greeting.style.display = _pendingGreeting.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _signature.text = _pendingSignature;
            if (_time != null) _time.text = _pendingTime;
            FillCard();
            _body.Clear();
            foreach (var p in _paragraphs)
            {
                var label = new Label(p) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("gw-carta-paragrafo");
                _body.Add(label);
            }
            Apply(BodyStart);
        }

        private void Apply(int size)
        {
            BodySize = size;
            var font = Mathf.Round(size * HandScale);
            foreach (var child in _body.Children())
            {
                child.style.fontSize = font;
                // Entre parágrafos o wrapTxt deixa uma linha vazia, que vale meia linha.
                child.style.marginBottom = size * 0.5f;
            }
        }

        private void OnBodyLayout(GeometryChangedEvent e) => Fit();

        private void Fit()
        {
            var bottom = _body.worldBound.yMax - _paper.worldBound.yMin;
            var card = _pendingCard != null ? _cardHeight : 0;
            if (bottom >= CanvasHeight - Mathf.Max(BodyReserve, card + BodyReserveOverCard) && BodySize > BodyFloor)
            {
                Apply(Mathf.Max(BodyFloor, BodySize - 2));
                return;
            }
            var floor = CanvasHeight - Mathf.Max(SignatureReserve, card + SignatureReserveOverCard);
            _signature.style.top = Mathf.Min(floor, bottom + SignatureGap) - SignatureAscent;
        }

        private void OnPlaceLayout(GeometryChangedEvent e)
        {
            if (_place.layout.width <= PlaceMaxWidth || _placeSize <= PlaceFloor) return;
            _placeSize--;
            _place.style.fontSize = _placeSize;
        }

        /// <summary>O carimbo em três linhas; o lugar perde o "-ON-SEA". HTML: GWselo, GWcarimbo(eid).split(" · ").</summary>
        private void FillPostmark()
        {
            if (_postmarkPlace == null) return;
            var parts = _pendingPostmark.Split(new[] { " \u00B7 " }, System.StringSplitOptions.None);
            _postmarkPlace.text = parts.Length > 0 ? parts[0].Replace("-ON-SEA", "") : "";
            _postmarkTime.text = parts.Length > 1 ? parts[1] : "";
            _postmarkDate.text = parts.Length > 2 ? parts[2] : "";
        }

        // HTML: GWselo, picote [3, 4] de 3 px em (1,5; 1,5; 53; 65) e moldura de 1,5 px em (7; 7; 42; 54), × 0,8.
        private static void DrawStamp(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = StampPerforation;
            p.lineWidth = 3 * StampScale;
            p.BeginPath();
            Dashed(p, new Rect(1.5f, 1.5f, 53, 65), 3, 4);
            p.Stroke();
            p.strokeColor = StampFrame;
            p.lineWidth = 1.5f * StampScale;
            p.BeginPath();
            var r = new Rect(7 * StampScale, 7 * StampScale, 42 * StampScale, 54 * StampScale);
            p.MoveTo(r.min);
            p.LineTo(new Vector2(r.xMax, r.yMin));
            p.LineTo(r.max);
            p.LineTo(new Vector2(r.xMin, r.yMax));
            p.ClosePath();
            p.Stroke();
        }

        // Um retângulo tracejado como o setLineDash do canvas, em coordenadas do selo antes da escala.
        private static void Dashed(Painter2D p, Rect r, float on, float off)
        {
            var corners = new[] { r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax), r.min };
            var phase = 0f;
            for (var i = 0; i < 4; i++)
            {
                var a = corners[i] * StampScale;
                var b = corners[i + 1] * StampScale;
                var len = Vector2.Distance(a, b);
                var dir = (b - a) / len;
                var t = 0f;
                while (t < len)
                {
                    var cycle = (on + off) * StampScale;
                    var inDash = phase < on * StampScale;
                    var step = Mathf.Min(len - t, inDash ? on * StampScale - phase : cycle - phase);
                    if (inDash)
                    {
                        p.MoveTo(a + dir * t);
                        p.LineTo(a + dir * (t + step));
                    }
                    t += step;
                    phase = (phase + step) % cycle;
                }
            }
        }

        // HTML: c.arc(0, 0, 40·s) e c.arc(0, 0, 33·s), traço de 2,5 px.
        private static void DrawPostmark(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var c = new Vector2(32, 32);
            p.strokeColor = PostmarkInk;
            p.lineWidth = 2.5f;
            foreach (var radius in new[] { 40 * StampScale, 33 * StampScale })
            {
                p.BeginPath();
                p.Arc(c, radius, Angle.Degrees(0), Angle.Degrees(360));
                p.Stroke();
            }
        }

        // A ficha mede depois do corpo: quando a altura muda, o corpo volta a caber desde o começo.
        private void OnCardLayout(GeometryChangedEvent e)
        {
            var h = _card.layout.height;
            if (Mathf.Approximately(h, _cardHeight)) return;
            _cardHeight = h;
            if (_pendingCard != null) Apply(BodyStart);
        }

        /// <summary>Monta a ficha. HTML: NV.fichaLetter (l1, l2) e NV.vidLetter.</summary>
        private void FillCard()
        {
            if (_card == null) return;
            _paper.EnableInClassList("gw-carta--ficha", _pendingCard != null);
            if (_pendingCard == null) return;
            var c = _pendingCard;
            _cardLine1.text = c.Line1;
            _cardLine2.text = c.Line2;
            _cardGlass.style.display = c.Glass == OrderCardGlass.None ? DisplayStyle.None : DisplayStyle.Flex;
            _card.EnableInClassList("gw-carta-ficha--tudo", c.Glass == OrderCardGlass.HasEverything);
            var titled = c.Glass == OrderCardGlass.Needs || c.Glass == OrderCardGlass.Relaxed;
            _cardGlassTitle.text = c.GlassTitle;
            _cardGlassTitle.style.display = titled ? DisplayStyle.Flex : DisplayStyle.None;
            _cardGlassNote.text = c.GlassNote;
            _cardGlassNote.style.display = c.Glass == OrderCardGlass.Needs ? DisplayStyle.None : DisplayStyle.Flex;
            _cardColumns.Clear();
            _cardColumns.style.display = c.Glass == OrderCardGlass.Needs ? DisplayStyle.Flex : DisplayStyle.None;
            if (c.Glass != OrderCardGlass.Needs) return;
            foreach (var col in c.Columns)
            {
                var box = new VisualElement { pickingMode = PickingMode.Ignore };
                box.AddToClassList("gw-carta-ficha-coluna");
                var swatch = new VisualElement { pickingMode = PickingMode.Ignore };
                swatch.AddToClassList("gw-carta-ficha-amostra");
                swatch.style.backgroundColor = col.Swatch;
                box.Add(swatch);
                box.Add(CardLabel(col.Label, "gw-carta-ficha-familia"));
                box.Add(string.IsNullOrEmpty(col.Shortfall)
                    ? CardLabel(col.OnRack, "gw-carta-ficha-tem")
                    : CardLabel(col.Shortfall, "gw-carta-ficha-falta"));
                _cardColumns.Add(box);
            }
        }

        private static Label CardLabel(string text, string cls)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            l.AddToClassList(cls);
            return l;
        }

        private System.Collections.Generic.IEnumerable<string> CardTexts()
        {
            var g = _pendingCard.Glass;
            yield return _cardLine1.text;
            yield return _cardLine2.text;
            if (g == OrderCardGlass.Needs || g == OrderCardGlass.Relaxed) yield return _cardGlassTitle.text;
            if (g == OrderCardGlass.HasEverything || g == OrderCardGlass.Relaxed) yield return _cardGlassNote.text;
            foreach (var l in _cardColumns.Query<Label>().ToList()) yield return l.text;
        }

        // HTML: for (ly = y + 46; ly < y + h − 8; ly += 34) linha de x + 10 a x + w − 10.
        private void DrawCardRules(MeshGenerationContext ctx)
        {
            var r = _card.contentRect;
            var p = ctx.painter2D;
            p.strokeColor = CardRule;
            p.lineWidth = 1;
            p.BeginPath();
            for (var y = 46f; y < r.height - 8; y += 34)
            {
                p.MoveTo(new Vector2(10, y));
                p.LineTo(new Vector2(r.width - 10, y));
            }
            p.Stroke();
        }

        // HTML: tracejado [5, 4] de x0 − 8 a W − 56 em y0 + 2 (o bloco começa em x0 + 4).
        private void DrawGlassDash(MeshGenerationContext ctx)
        {
            if (_pendingCard == null || _pendingCard.Glass == OrderCardGlass.HasEverything) return;
            var p = ctx.painter2D;
            p.strokeColor = CardDash;
            p.lineWidth = 1;
            p.BeginPath();
            for (var x = -12f; x < 520; x += 9)
            {
                p.MoveTo(new Vector2(x, 2));
                p.LineTo(new Vector2(Mathf.Min(x + 5, 520), 2));
            }
            p.Stroke();
        }

        // HTML: o clipe em (cx, cy) = (x + 16, y − 16): desce de cy + 56 a cy + 6, meia-volta de raio 7, desce a
        // cy + 44, meia-volta de raio 5 e sobe a cy + 14. O elemento começa em (x + 12, y − 20).
        private static void DrawClip(MeshGenerationContext ctx)
        {
            const float cx = 4, cy = 4;
            var p = ctx.painter2D;
            p.strokeColor = ClipWire;
            p.lineWidth = 3.2f;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(cx, cy + 56));
            p.LineTo(new Vector2(cx, cy + 6));
            p.Arc(new Vector2(cx + 7, cy + 6), 7, Angle.Degrees(180), Angle.Degrees(360), ArcDirection.Clockwise);
            p.LineTo(new Vector2(cx + 14, cy + 44));
            p.Arc(new Vector2(cx + 9, cy + 44), 5, Angle.Degrees(0), Angle.Degrees(180), ArcDirection.Clockwise);
            p.LineTo(new Vector2(cx + 4, cy + 14));
            p.Stroke();
        }
    }
}
