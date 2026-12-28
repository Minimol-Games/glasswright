using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C01 · o verso da foto de 1889, com a letra da Ada, num painel de 300 × 244. HTML: GW94fotoDraw com NV.fotoVerso.
    /// </summary>
    public sealed class PhotoBackPaperView : MonoBehaviour
    {
        private const int CanvasWidth = 300;
        private const int CanvasHeight = 244;

        // HTML: as linhas descem 34 e 26 px, mais juntas que a altura natural da Caveat.
        private const string FirstLines = "<line-height=34px>", SecondLines = "<line-height=26px>";

        [SerializeField] private UIDocument _document;

        [Tooltip("A face do verso.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do desenho (HTML: canvas de 600 com k = 2).")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 2f;

        [Tooltip("T7TX foto.verso, b7ec80b0")]
        [SerializeField] private LocalizedString _first;

        [Tooltip("T7TX foto.verso3, 275b0a8c")]
        [SerializeField] private LocalizedString _second;

        [Tooltip("04642629: \"Merrowby-on-Sea · verão de 1889\"")]
        [SerializeField] private LocalizedString _place;

        private PaperTexture _paperTexture;

        public RenderTexture Texture => _paperTexture?.Texture;

        /// <summary>O que está escrito (testes), separado por "|".</summary>
        internal string Shown => Text("verso-primeira").Replace(FirstLines, "") + "|" + Text("verso-segunda").Replace(SecondLines, "") + "|"
            + Text("verso-lugar");

        private void Awake()
        {
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, _sheet, CanvasWidth, CanvasHeight, _pixelRatio, "PhotoBackPaper");
        }

        // O painel é refeito quando o cômodo volta a ser ligado.
        private void OnEnable() => Write();

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>Escreve o verso na língua do jogo.</summary>
        public void Write()
        {
            var root = _document.rootVisualElement;
            if (root == null) return;
            root.Q<Label>("verso-primeira").text = FirstLines + _first.GetLocalizedString();
            root.Q<Label>("verso-segunda").text = SecondLines + _second.GetLocalizedString();
            root.Q<Label>("verso-lugar").text = _place.GetLocalizedString();
        }

        private string Text(string label) => _document.rootVisualElement.Q<Label>(label).text;
    }
}
