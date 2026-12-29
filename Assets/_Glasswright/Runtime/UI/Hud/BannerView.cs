using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// C11 · o banner da casa: título, um bilhete opcional, um valor com a moeda e o botão que continua. Enter, Espaço
    /// e o A do gamepad apertam o botão. Só mostra: quem abre e o que o botão faz é de quem chama.
    /// O desenho é do <see cref="BannerArt"/>. HTML: Oe.banner(título, sub, botão, cb, top, lado), #banner, .gw10recibo, .coin.
    /// </summary>
    public sealed class BannerView : MonoBehaviour
    {
        private const string HiddenClass = "gw-banner-tela--oculto";
        private const string EmptyReceiptClass = "gw-banner__bilhete--vazio";
        private const string LowClass = "gw-banner--baixo";
        private const string CardClass = "gw-banner--lado";
        private const string YardClass = "gw-banner--patio";
        private const string NoCoinClass = "gw-banner__moeda--oculta";

        [SerializeField] private UIDocument _document;

        private VisualElement _screen;
        private VisualElement _banner;
        private Label _title;
        private VisualElement _note;
        private Label _receipt;
        private Label _total;
        private VisualElement _coin;
        private Button _button;
        private Label _key;
        private Label _buttonText;
        private Action _onButton;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        public string TitleText => _title?.text;

        public string ReceiptText => _receipt?.text;

        public string TotalText => _total?.text;

        public string ButtonText => _buttonText?.text;

        /// <summary>A tecla ou o botão do gamepad desenhado no botão (HTML: He("A")).</summary>
        public string KeyText => _key?.text;

        /// <summary>A borda de cima do banner, em fração da altura da tela (para os testes).</summary>
        internal float TopFraction => _banner.layout.y / _screen.layout.height;

        /// <summary>A borda de baixo, contando a subida que o mantém na tela (para os testes).</summary>
        internal float BottomFraction => (_banner.layout.yMax + _banner.style.translate.value.y.value) / _screen.layout.height;

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            _screen = root.Q("banner-tela");
            _title = root.Q<Label>("banner-titulo");
            _note = root.Q("banner-bilhete");
            _receipt = root.Q<Label>("banner-recibo");
            _total = root.Q<Label>("banner-total");
            _button = root.Q<Button>("banner-botao");
            _banner = root.Q("banner");
            _coin = root.Q("banner-moeda");
            _key = root.Q<Label>("banner-botao-tecla");
            _buttonText = root.Q<Label>("banner-botao-texto");
            if (_screen == null) return;
            _banner.generateVisualContent += DrawBanner;
            _banner.RegisterCallback<GeometryChangedEvent>(KeepOnScreen);
            _note.generateVisualContent += BannerArt.DrawNote;
            _coin.generateVisualContent += BannerArt.DrawCoin;
            _button.clicked += Press;
        }

        private void OnDisable()
        {
            if (_screen == null) return;
            _banner.generateVisualContent -= DrawBanner;
            _banner.UnregisterCallback<GeometryChangedEvent>(KeepOnScreen);
            _note.generateVisualContent -= BannerArt.DrawNote;
            _coin.generateVisualContent -= BannerArt.DrawCoin;
            _button.clicked -= Press;
        }

        private void DrawBanner(MeshGenerationContext ctx)
        {
            if (IsCard) BannerArt.DrawCard(ctx);
            else BannerArt.DrawStrip(ctx);
        }

        // Um recibo longo ou a letra grande passariam do pé da tela, e o botão com eles: a faixa sobe o que falta.
        private void KeepOnScreen(GeometryChangedEvent e)
        {
            var over = Mathf.Max(0, _banner.layout.yMax - _screen.layout.height);
            _banner.style.translate = new Translate(0, -over);
        }

        /// <summary>A tecla ou o botão do gamepad que aperta o botão do banner; chamar antes de mostrar.</summary>
        public void SetKey(string glyph, bool pad)
        {
            if (_screen == null) OnEnable();
            HudKeyLabel.Set(_key, "A", glyph ?? "", pad);
        }

        /// <summary>Mostra o banner; o botão chama <paramref name="onButton"/> uma vez e fecha.</summary>
        public void Show(string title, string receipt, string total, string button, Action onButton) =>
            Show(title, receipt, total, button, onButton, true, BannerPlace.Strip);

        /// <summary>O banner sem moeda nem bilhete: só o título, um texto e o botão, em <paramref name="place"/>.</summary>
        public void ShowText(string title, string text, string button, Action onButton, BannerPlace place = BannerPlace.Strip) =>
            Show(title, null, text, button, onButton, false, place);

        /// <summary>O banner é o cartão ao lado, e não a faixa.</summary>
        public bool IsCard => _banner != null && _banner.ClassListContains(CardClass);

        /// <summary>A moeda ao lado do total (para os testes).</summary>
        public bool CoinShown => _coin != null && !_coin.ClassListContains(NoCoinClass);

        private void Show(string title, string receipt, string total, string button, Action onButton, bool coin,
            BannerPlace place)
        {
            if (_screen == null) OnEnable();
            _banner.EnableInClassList(LowClass, place == BannerPlace.LowStrip);
            _banner.EnableInClassList(CardClass, place == BannerPlace.WindowCard || place == BannerPlace.YardCard);
            _banner.EnableInClassList(YardClass, place == BannerPlace.YardCard);
            _banner.MarkDirtyRepaint();
            _title.text = title ?? "";
            _receipt.text = receipt ?? "";
            _note.EnableInClassList(EmptyReceiptClass, string.IsNullOrEmpty(receipt));
            _total.text = total ?? "";
            _coin?.EnableInClassList(NoCoinClass, !coin);
            _buttonText.text = button ?? "";
            _onButton = onButton;
            _screen.RemoveFromClassList(HiddenClass);
            _button.Focus();
        }

        public void Hide()
        {
            _onButton = null;
            _screen?.AddToClassList(HiddenClass);
        }

        /// <summary>Aperta o botão (o clique, Enter, Espaço ou A). HTML: Oe.bannerCb → bannerOff e a continuação.</summary>
        public void Press()
        {
            if (!Shown) return;
            var then = _onButton;
            Hide();
            then?.Invoke();
        }

        private void Update()
        {
            if (!Shown) return;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                              k.spaceKey.wasPressedThisFrame) ||
                pad != null && pad.buttonSouth.wasPressedThisFrame)
                Press();
        }
    }
}
