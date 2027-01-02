using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C12 · a etiqueta de papel de um alfinete do mapa (HTML: l.ft = ft(330, 86, z_), plano de 0,24 × 0,0626 ao lado
    /// do alfinete): o nome do destino em negrito e uma linha em itálico; fundo creme quando o destino está pendente.
    /// </summary>
    public sealed class MapTagView : MonoBehaviour
    {
        private const int Width = 330;
        private const int Height = 86;
        private const string LitClass = "gw-mapa-etiqueta--acesa";
        private const string FocusClass = "gw-mapa-etiqueta--foco";

        // HTML: a arte cabe em 56 × 62, centrada numa faixa de 60 a 14 px da direita.
        private const float SealMaxWidth = 56;
        private const float SealMaxHeight = 62;
        private const float SealCentre = Width - 14 - 30;

        // O nome encolhe para acabar 6 px antes do selo (HTML: a 76 px da direita); no HTML ele passa por baixo.
        private const float NameSize = 30;
        private const float NameRoom = Width - 76 - 6 - 14;

        [SerializeField] private UIDocument _document;

        [Tooltip("O plano da etiqueta que recebe a textura.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas.")]
        [SerializeField] private float _pixelRatio = 1f;

        private PaperTexture _paperTexture;
        private VisualElement _root;
        private Label _name;
        private Label _line;
        private VisualElement _seal;
        private VisualElement _sealArt;

        public RenderTexture Texture => _paperTexture?.Texture;
        public string NameText => _name?.text ?? "";
        public string LineText => _line?.text ?? "";
        public bool Lit => _root != null && _root.ClassListContains(LitClass);

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, _sheet, Width, Height, _pixelRatio, "MapTag");
        }

        private void OnEnable()
        {
            _root = _document.rootVisualElement.Q("etiqueta");
            _name = _root?.Q<Label>("etiqueta-nome");
            _name?.RegisterCallback<GeometryChangedEvent>(_ => FitName());
            _line = _root?.Q<Label>("etiqueta-linha");
            _seal = _root?.Q("etiqueta-selo");
            _sealArt = _root?.Q("etiqueta-selo-arte");
        }

        public bool ShowsAction => _root != null && _root.ClassListContains(FocusClass);
        public bool HasSeal => _seal != null && _seal.style.display == DisplayStyle.Flex;

        /// <summary>A linha de baixo: o estado do destino ou, na etiqueta em foco, o que há para fazer lá.</summary>
        public void ShowLine(string line, bool action)
        {
            if (_line == null) return;
            _line.text = line;
            _root.EnableInClassList(FocusClass, action);
        }

        /// <summary>O selo do cliente atendido: a arte em sépia com a moldura na cor do vitral (HTML: NV.selo em z_).</summary>
        public void ShowSeal(Texture art, Color color)
        {
            if (_seal == null) return;
            var on = art != null;
            _seal.style.display = _sealArt.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            FitName();
            if (!on) return;
            _seal.style.borderTopColor = _seal.style.borderRightColor = color;
            _seal.style.borderBottomColor = _seal.style.borderLeftColor = color;
            var k = Mathf.Min(SealMaxWidth / art.width, SealMaxHeight / art.height);
            _sealArt.style.backgroundImage = art is RenderTexture rt ? Background.FromRenderTexture(rt) : new StyleBackground((Texture2D)art);
            _sealArt.style.left = SealCentre - art.width * k / 2;
            _sealArt.style.width = art.width * k;
            _sealArt.style.height = art.height * k;
        }

        /// <summary>Preenche a etiqueta (HTML: z_(n, e, t, i, s), com s = l.id === de.cur &amp;&amp; Ch()).</summary>
        public void Show(string name, string line, bool lit)
        {
            if (_root == null) OnEnable();
            if (_root == null) return;
            _name.text = name;
            _line.text = line;
            _root.EnableInClassList(LitClass, lit);
        }

        private void FitName()
        {
            var width = _name.layout.width;
            var size = _name.resolvedStyle.fontSize;
            if (float.IsNaN(width) || width <= 0 || size <= 0) return;
            var full = width * NameSize / size;
            var fitted = HasSeal && full > NameRoom ? Mathf.Floor(NameSize * NameRoom / full) : NameSize;
            if (!Mathf.Approximately(fitted, size)) _name.style.fontSize = fitted;
        }

        private void OnDestroy() => _paperTexture?.Release();
    }
}
