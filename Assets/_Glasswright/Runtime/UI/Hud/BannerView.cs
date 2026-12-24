using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// C11 · o banner da casa: título, um bilhete opcional, um valor com a moeda e o botão que continua. Enter, Espaço
    /// e o A do gamepad apertam o botão. Só mostra: quem abre e o que o botão faz é de quem chama.
    /// HTML: Oe.banner(título, sub, botão, cb, top), #banner, .gw10recibo, .coin.
    /// </summary>
    public sealed class BannerView : MonoBehaviour
    {
        private const string HiddenClass = "gw-banner-tela--oculto";
        private const string EmptyReceiptClass = "gw-banner__recibo--vazio";
        private const string SideClass = "gw-banner--lado";
        private const string NoCoinClass = "gw-banner__moeda--oculta";

        // HTML: #banner, o papel #F1E6CC e o fio #B88A3A, sumindo nas pontas (0 → 14% → 86% → 100%).
        private static readonly Color Paper = new Color(241 / 255f, 230 / 255f, 204 / 255f);
        private static readonly Color Rule = new Color(184 / 255f, 138 / 255f, 58 / 255f);

        // HTML: .coin, aro #8A6420, anel de papel e miolo #B88A3A.
        private static readonly Color CoinRim = new Color(138 / 255f, 100 / 255f, 32 / 255f);

        [SerializeField] private UIDocument _document;

        private VisualElement _screen;
        private VisualElement _banner;
        private Label _title;
        private Label _receipt;
        private Label _total;
        private VisualElement _coin;
        private Button _button;
        private Action _onButton;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        public string TitleText => _title?.text;

        public string ReceiptText => _receipt?.text;

        public string TotalText => _total?.text;

        public string ButtonText => _button?.text;

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            _screen = root.Q("banner-tela");
            _title = root.Q<Label>("banner-titulo");
            _receipt = root.Q<Label>("banner-recibo");
            _total = root.Q<Label>("banner-total");
            _button = root.Q<Button>("banner-botao");
            _banner = root.Q("banner");
            if (_banner != null) _banner.generateVisualContent += DrawStrip;
            _coin = root.Q("banner-moeda");
            if (_coin != null) _coin.generateVisualContent += DrawCoin;
            if (_button != null) _button.clicked += Press;
        }

        private void OnDisable()
        {
            if (_button != null) _button.clicked -= Press;
        }

        /// <summary>Mostra o banner; o botão chama <paramref name="onButton"/> uma vez e fecha.</summary>
        public void Show(string title, string receipt, string total, string button, Action onButton) =>
            Show(title, receipt, total, button, onButton, true, false);

        /// <summary>O banner sem moeda nem bilhete: só o título, um texto e o botão (o pacote e o disco).</summary>
        public void ShowText(string title, string text, string button, Action onButton) =>
            Show(title, null, text, button, onButton, false, false);

        /// <summary>O banner como um cartão de papel à direita, sem cobrir a janela (HTML: Oe.banner(…, "sideL")).</summary>
        public void ShowCard(string title, string text, string button, Action onButton) =>
            Show(title, null, text, button, onButton, false, true);

        /// <summary>O banner é o cartão ao lado, e não a faixa.</summary>
        public bool IsCard => _banner != null && _banner.ClassListContains(SideClass);

        /// <summary>O texto abaixo do título: o total com a moeda ou o texto do pacote (para os testes).</summary>
        public bool CoinShown => _coin != null && !_coin.ClassListContains(NoCoinClass);

        private void Show(string title, string receipt, string total, string button, Action onButton, bool coin, bool card)
        {
            if (_screen == null) OnEnable();
            _banner?.EnableInClassList(SideClass, card);
            _title.text = title ?? "";
            _receipt.text = receipt ?? "";
            _receipt.EnableInClassList(EmptyReceiptClass, string.IsNullOrEmpty(receipt));
            _total.text = total ?? "";
            _coin?.EnableInClassList(NoCoinClass, !coin);
            _button.text = button ?? "";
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

        // HTML: background linear-gradient(90deg, transparent, #F1E6CC 14%, #F1E6CC 86%, transparent) e os fios de 1px.
        private static void DrawStrip(MeshGenerationContext ctx)
        {
            if (ctx.visualElement.ClassListContains(SideClass)) return;
            var full = new Rect(0, 0, ctx.visualElement.layout.width, ctx.visualElement.layout.height);
            if (full.width <= 0 || full.height <= 0) return;
            Fade(ctx, full, Paper);
            Fade(ctx, new Rect(0, 0, full.width, 1), Rule);
            Fade(ctx, new Rect(0, full.height - 1, full.width, 1), Rule);
        }

        // Uma faixa que vai do transparente à cor em 14% e volta em 86%, com a cor por vértice.
        private static void Fade(MeshGenerationContext ctx, Rect r, Color c)
        {
            var clear = new Color(c.r, c.g, c.b, 0);
            var xs = new[] { r.xMin, r.xMin + r.width * 0.14f, r.xMin + r.width * 0.86f, r.xMax };
            var colors = new[] { clear, c, c, clear };
            var mesh = ctx.Allocate(8, 18);
            for (var k = 0; k < 4; k++)
            {
                mesh.SetNextVertex(new Vertex { position = new Vector3(xs[k], r.yMin, Vertex.nearZ), tint = colors[k] });
                mesh.SetNextVertex(new Vertex { position = new Vector3(xs[k], r.yMax, Vertex.nearZ), tint = colors[k] });
            }
            for (var k = 0; k < 3; k++)
            {
                var a = (ushort)(k * 2);
                mesh.SetNextIndex(a);
                mesh.SetNextIndex((ushort)(a + 2));
                mesh.SetNextIndex((ushort)(a + 1));
                mesh.SetNextIndex((ushort)(a + 1));
                mesh.SetNextIndex((ushort)(a + 2));
                mesh.SetNextIndex((ushort)(a + 3));
            }
        }

        // HTML: .coin, aro de .14em, anel de papel de .14em e miolo #B88A3A.
        private static void DrawCoin(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.width;
            if (size <= 0) return;
            var p = ctx.painter2D;
            var centre = new Vector2(size / 2, size / 2);
            Disc(p, centre, size / 2, CoinRim);
            Disc(p, centre, size / 2 - size * 0.14f, Paper);
            Disc(p, centre, size / 2 - size * 0.28f, Rule);
        }

        private static void Disc(Painter2D p, Vector2 centre, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(centre, radius, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
        }
    }
}
