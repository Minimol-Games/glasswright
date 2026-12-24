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

        [SerializeField] private UIDocument _document;

        [Tooltip("O plano da etiqueta que recebe a textura.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do canvas.")]
        [SerializeField] private float _pixelRatio = 1f;

        private PaperTexture _paperTexture;
        private VisualElement _root;
        private Label _name;
        private Label _line;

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
            _line = _root?.Q<Label>("etiqueta-linha");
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

        private void OnDestroy() => _paperTexture?.Release();
    }
}
