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

        // HTML: o corpo cabe se y + altura < H − 190; a assinatura vai em min(H − 96, y + 60) (linha de base).
        private const float BodyLimit = CanvasHeight - 190;
        private const float SignatureFloor = CanvasHeight - 96;
        private const float SignatureGap = 60;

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
            _body?.RegisterCallback<GeometryChangedEvent>(OnBodyLayout);
            if (_paragraphs.Length > 0) Fill();
        }

        private void OnDisable() => _body?.UnregisterCallback<GeometryChangedEvent>(OnBodyLayout);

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
            string time = "")
        {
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
            _greeting.text = _pendingGreeting;
            _greeting.style.display = _pendingGreeting.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _signature.text = _pendingSignature;
            if (_time != null) _time.text = _pendingTime;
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

        private void OnBodyLayout(GeometryChangedEvent e)
        {
            var bottom = _body.worldBound.yMax - _paper.worldBound.yMin;
            if (bottom >= BodyLimit && BodySize > BodyFloor)
            {
                Apply(Mathf.Max(BodyFloor, BodySize - 2));
                return;
            }
            var baseline = Mathf.Min(SignatureFloor, bottom + SignatureGap);
            _signature.style.top = baseline - SignatureAscent;
        }
    }
}
