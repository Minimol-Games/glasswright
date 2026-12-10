using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Glasswright.Framework.Input;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D07 · a interface do polimento por cima da mesa (HTML: ftq_polir): o botão "Pular polimento" a 120 px do pé, a
    /// dica a 150 px do topo (só no polir à mão; some a 35% do pó), o selo de latão do fim (HTML: gwSelo, "vidro limpo"
    /// ou "limpo até os cantos") e o cursor de pano sobre o pó (o cursor CSS do .ftq-giz). O botão pega o clique do mouse
    /// e o A do cursor do gamepad sobre ele. Só mostra e chama o <see cref="TablePolish.Skip"/>; o polimento vem do
    /// <see cref="IPolishOverlay"/> ligado no Inspector, e os textos, da Localization (tabela UI). O selo sai em 2,3 s
    /// (1,8 s com o movimento reduzido), sem a entrada animada, que fica para o Juice (A03, Fase 4).
    /// Depois da camada do pó (120) em cada quadro.
    /// </summary>
    [DefaultExecutionOrder(130)]
    public sealed class PolishOverlayView : MonoBehaviour
    {
        private const string HintVisibleClass = "ftq-polir-dica--visivel";
        private const string HintGoneClass = "ftq-polir-dica--some";
        private const string SkipVisibleClass = "ftq-polir-pular--visivel";
        private const string SealVisibleClass = "gw-selo--visivel";
        private const string CursorVisibleClass = "ftq-giz-cursor--visivel";

        // HTML: .ftq-polir-dica (top 150px), .ftq-polir-pular (bottom 120px) e .t06 .gw-selo (top 128px), centrados.
        private static readonly double2 HintAnchor = new double2(TableLayout.ScreenWidth / 2, 150);
        private static readonly double2 SkipAnchor =
            new double2(TableLayout.ScreenWidth / 2, TableLayout.ScreenHeight - 120);
        private static readonly double2 SealAnchor = new double2(TableLayout.ScreenWidth / 2, 128);

        // HTML: gwSelo, o .sai aos 2,3 s (1,8 s no movimento reduzido).
        private const float SealTime = 2.3f;
        private const float SealTimeReduced = 1.8f;

        // HTML: o cursor do pano tem 40 × 40 px de tela, como todo cursor CSS (não escala com o palco).
        private const float CursorSize = 40;

        [SerializeField] private UIDocument _document;

        [Tooltip("A camada do pó da mesa (implementa IPolishOverlay).")]
        [SerializeField] private MonoBehaviour _source;

        [Tooltip("O cursor do gamepad (implementa IVirtualCursor): o A sobre o botão pula o polimento.")]
        [SerializeField] private MonoBehaviour _virtualCursor;

        [SerializeField] private LocalizedString _skip;
        [SerializeField] private LocalizedString _hint;

        [Header("Selo do fim (HTML: gwSelo)")]
        [SerializeField] private LocalizedString _sealClean;
        [SerializeField] private LocalizedString _sealCorners;

        private IPolishOverlay _overlay;
        private IVirtualCursor _cursor;
        private VisualElement _root;
        private VisualElement _hintAnchor;
        private Label _hintLabel;
        private VisualElement _skipAnchor;
        private Button _skipButton;
        private VisualElement _sealAnchor;
        private VisualElement _seal;
        private Label _sealText;
        private VisualElement _clothCursor;
        private Locale _locale;
        private TablePolish _shown;
        private TablePolish _sealed;
        private float _sealUntil;
        private bool _padWasPressed;
        private bool _hidingSystemCursor;

        /// <summary>O texto do botão de pular na tela; null escondido (para os testes).</summary>
        internal string SkipText => Visible(_skipButton, SkipVisibleClass) ? _skipButton.text : null;

        /// <summary>O texto da dica na tela; null escondida ou sumindo.</summary>
        internal string HintText => Visible(_hintLabel, HintVisibleClass) && !_hintLabel.ClassListContains(HintGoneClass)
            ? _hintLabel.text
            : null;

        /// <summary>O texto do selo na tela; null escondido.</summary>
        internal string SealText => Visible(_seal, SealVisibleClass) ? _sealText.text : null;

        /// <summary>O cursor de pano aparece no lugar do cursor do sistema.</summary>
        internal bool ClothCursorShown => Visible(_clothCursor, CursorVisibleClass);

        /// <summary>O botão de pular, para os testes acharem o seu lugar na janela.</summary>
        internal Button SkipButton => _skipButton;

        private void OnEnable()
        {
            _overlay = _source as IPolishOverlay;
            _cursor = _virtualCursor as IVirtualCursor;
            _root = _document != null ? _document.rootVisualElement : null;
            _hintAnchor = _root?.Q("polish-hint-anchor");
            _hintLabel = _root?.Q<Label>("polish-hint");
            _skipAnchor = _root?.Q("polish-skip-anchor");
            _skipButton = _root?.Q<Button>("polish-skip");
            _sealAnchor = _root?.Q("polish-seal-anchor");
            _seal = _root?.Q("polish-seal");
            _sealText = _root?.Q<Label>("polish-seal-text");
            _clothCursor = _root?.Q("polish-cursor");
            if (_skipButton != null) _skipButton.clicked += OnSkip;
            _locale = null;
        }

        private void OnDisable()
        {
            if (_skipButton != null) _skipButton.clicked -= OnSkip;
            ShowSystemCursor();
        }

        private void OnSkip() => _overlay?.Polish?.Skip();

        private void LateUpdate()
        {
            if (_root == null || _root.panel == null) return;
            if (_locale != LocalizationSettings.SelectedLocale)
            {
                _locale = LocalizationSettings.SelectedLocale;
                _shown = null;
            }
            var polish = _overlay?.Polish;
            if (polish != _shown)
            {
                _shown = polish;
                if (polish != null)
                {
                    _skipButton.text = _skip.GetLocalizedString();
                    _hintLabel.text = _hint.GetLocalizedString();
                }
            }

            // HTML: a dica só no polir à mão, com o .some (opacidade em ,4 s) depois de 35% do pó; o botão e a dica
            // saem no fim.
            var hint = polish != null && polish.Mode == PolishMode.Gesture && !polish.Finished;
            _hintLabel.EnableInClassList(HintVisibleClass, hint);
            _hintLabel.EnableInClassList(HintGoneClass, hint && !polish.HintVisible);
            if (hint) PlaceOnScreen(_hintAnchor, HintAnchor);

            var skip = polish != null && polish.SkipVisible;
            _skipButton.EnableInClassList(SkipVisibleClass, skip);
            if (skip)
            {
                PlaceOnScreen(_skipAnchor, SkipAnchor);
                PadSkip();
            }
            else _padWasPressed = _cursor != null && _cursor.Pressed;

            UpdateSeal();
            UpdateClothCursor(polish);
        }

        // O A do cursor do gamepad sobre o botão o aperta, como o clique do gp-cursor do HTML.
        private void PadSkip()
        {
            var pressed = _cursor != null && _cursor.Visible && _cursor.Pressed;
            if (pressed && !_padWasPressed && Picks(_cursor.ScreenPixel) == _skipButton) OnSkip();
            _padWasPressed = pressed;
        }

        private void UpdateSeal()
        {
            if (_seal == null) return;
            var last = _overlay?.LastPolish;
            if (last != null && last != _sealed && last.Finished)
            {
                // HTML: gwSelo no fim, uma vez por polimento; só no polir à mão e sem pular.
                _sealed = last;
                if (last.Seal != PolishSeal.None)
                {
                    _sealText.text = (last.Seal == PolishSeal.Corners ? _sealCorners : _sealClean).GetLocalizedString();
                    _sealUntil = Time.unscaledTime + (last.ReducedMotion ? SealTimeReduced : SealTime);
                    _seal.AddToClassList(SealVisibleClass);
                }
            }
            var visible = _seal.ClassListContains(SealVisibleClass);
            if (visible && Time.unscaledTime >= _sealUntil)
            {
                _seal.RemoveFromClassList(SealVisibleClass);
                return;
            }
            if (visible) PlaceOnScreen(_sealAnchor, SealAnchor);
        }

        // HTML: o .ftq-giz tem o cursor de pano; o pano segue o mouse sobre o pó e o cursor do sistema some. Com o
        // cursor do gamepad na tela, fica o anel dele.
        private void UpdateClothCursor(TablePolish polish)
        {
            if (_clothCursor == null) return;
            var mouse = Mouse.current;
            var pixel = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            var show = polish != null && !polish.Finished && mouse != null && (_cursor == null || !_cursor.Visible) &&
                       _overlay.IsOverDust(pixel) && Picks(pixel) == null;
            _clothCursor.EnableInClassList(CursorVisibleClass, show);
            if (show)
            {
                var at = ToPanel(pixel);
                var probe = ToPanel(pixel + new Vector2(CursorSize, 0));
                var k = (probe.x - at.x) / CursorSize;
                _clothCursor.style.left = at.x;
                _clothCursor.style.top = at.y;
                _clothCursor.style.scale = new Scale(new Vector3(k, k, 1));
                HideSystemCursor();
            }
            else ShowSystemCursor();
        }

        private void HideSystemCursor()
        {
            if (_hidingSystemCursor) return;
            _hidingSystemCursor = true;
            UnityEngine.Cursor.visible = false;
        }

        private void ShowSystemCursor()
        {
            if (!_hidingSystemCursor) return;
            _hidingSystemCursor = false;
            UnityEngine.Cursor.visible = true;
        }

        // O elemento que pega o ponteiro no pixel da janela, ou null (o resto da tela ignora o ponteiro).
        private VisualElement Picks(Vector2 pixel)
        {
            var picked = _root.panel.Pick(ToPanel(pixel));
            return picked == null || picked == _root ? null : picked;
        }

        // Um elemento da tela da mesa (1920 × 1080) no lugar e na escala em que a mesa está na janela.
        private void PlaceOnScreen(VisualElement e, double2 logical)
        {
            var at = ToPanel(_overlay.LogicalToScreenPixel(logical));
            var probe = ToPanel(_overlay.LogicalToScreenPixel(logical + new double2(100, 0)));
            var k = Vector2.Distance(at, probe) / 100;
            e.style.left = at.x;
            e.style.top = at.y;
            e.style.scale = new Scale(new Vector3(k, k, 1));
        }

        // A janela tem y para cima; o painel, para baixo.
        private Vector2 ToPanel(Vector2 pixel) =>
            RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(pixel.x, Screen.height - pixel.y));

        private static bool Visible(VisualElement e, string visibleClass) =>
            e != null && e.ClassListContains(visibleClass);

        private void OnValidate()
        {
            if (_source != null && !(_source is IPolishOverlay)) _source = null;
            if (_virtualCursor != null && !(_virtualCursor is IVirtualCursor)) _virtualCursor = null;
        }
    }
}
