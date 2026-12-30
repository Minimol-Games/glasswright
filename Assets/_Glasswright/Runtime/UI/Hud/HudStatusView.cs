using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// E10 · o canto do HUD da casa: a pílula da lata (moeda, saldo e "xelins") e a pílula da data, que abre o painel do
    /// calendário; o cantinho dobrado enquanto nada está pendente; tudo some até a primeira encomenda aceita. Só mostra:
    /// o saldo e a data vêm de quem chama. HTML: #gwHud, #gwCoins, #gwDatePill, body.gwHudCedo. O contador animado
    /// (GWdX.hudConta) fica com o Juice (decisão 6).
    /// </summary>
    public sealed class HudStatusView : MonoBehaviour
    {
        private const string EarlyClass = "gw-status--cedo";
        private const string FoldClass = "gw-status__date--dobra";

        // HTML: .coin #e6b24c com o aro de dentro #b9862c; o cantinho #e9dcb8 sobre #8a6a3a.
        private static readonly Color Coin = new Color(230 / 255f, 178 / 255f, 76 / 255f);
        private static readonly Color CoinRing = new Color(185 / 255f, 134 / 255f, 44 / 255f);
        private static readonly Color FoldPaper = new Color(233 / 255f, 220 / 255f, 184 / 255f);
        private static readonly Color FoldShadow = new Color(138 / 255f, 106 / 255f, 58 / 255f);

        [SerializeField] private UIDocument _document;

        private VisualElement _root;
        private Label _count;
        private Label _unit;
        private VisualElement _date;
        private Label _dateText;
        private VisualElement _pause;
        private Label _pauseText;

        /// <summary>O clique na pílula da data (HTML: NV.calPainel(!NV.virarLiberado())).</summary>
        public event Action DateClicked;

        /// <summary>O clique na pílula da Pausa (HTML: #gwPauseBtn → NV.pause(!0)).</summary>
        public event Action PauseClicked;

        internal bool Shown => PauseShown && !_root.ClassListContains(EarlyClass);
        internal bool PauseShown => _root != null && _root.style.display != DisplayStyle.None;
        internal string CountText => _count?.text;
        internal string UnitText => _unit?.text;
        internal string DateText => _dateText?.text;
        internal bool Folded => _date != null && _date.ClassListContains(FoldClass);
        internal string PauseText => _pauseText?.text;

        private void OnEnable()
        {
            var doc = _document != null ? _document.rootVisualElement : null;
            if (doc == null) return;
            _root = doc.Q("status");
            _count = doc.Q<Label>("status-count");
            _unit = doc.Q<Label>("status-unit");
            _date = doc.Q("status-date");
            _dateText = doc.Q<Label>("status-date-text");
            foreach (var pill in doc.Query(className: "gw-status__pill").ToList()) pill.generateVisualContent += PillPaper.Draw;
            var coin = doc.Q("status-coin");
            if (coin != null) coin.generateVisualContent += DrawCoin;
            var fold = doc.Q("status-fold");
            if (fold != null) fold.generateVisualContent += DrawFold;
            _date?.RegisterCallback<ClickEvent>(OnDateClick);
            _pause = doc.Q("status-pause");
            _pauseText = doc.Q<Label>("status-pause-text");
            _pause?.RegisterCallback<ClickEvent>(OnPauseClick);
            var icon = doc.Q("status-pause-icon");
            if (icon != null) icon.generateVisualContent += DrawPauseIcon;
        }

        private void OnDisable()
        {
            _date?.UnregisterCallback<ClickEvent>(OnDateClick);
            _pause?.UnregisterCallback<ClickEvent>(OnPauseClick);
        }

        /// <summary>Mostra ou esconde as pílulas (HTML: body.gwContempla #gwHud e #gwPauseBtn).</summary>
        public void SetVisible(bool on)
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root != null) root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>O canto só existe nos cômodos (HTML: #gwHud some com a cena "S").</summary>
        public void SetInRoom(bool on)
        {
            if (_root == null) OnEnable();
            if (_root != null) _root.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>O texto da pílula da Pausa.</summary>
        public void SetPauseText(string text)
        {
            if (_root == null) OnEnable();
            if (_pauseText != null) _pauseText.text = text ?? "";
        }

        /// <summary>Clica a pílula da Pausa, para os testes.</summary>
        internal void ClickPause() => PauseClicked?.Invoke();

        private void OnPauseClick(ClickEvent e)
        {
            e.StopPropagation();
            PauseClicked?.Invoke();
        }

        // HTML: o svg 24 × 24 com M7 5v14 e M17 5v14, traço 2,4 de pontas redondas.
        private static void DrawPauseIcon(MeshGenerationContext ctx)
        {
            var w = ctx.visualElement.layout.width;
            if (w <= 0) return;
            var k = w / 24f;
            var p = ctx.painter2D;
            p.strokeColor = new Color(43 / 255f, 28 / 255f, 17 / 255f);
            p.lineWidth = 2.4f * k;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(new Vector2(7 * k, 5 * k));
            p.LineTo(new Vector2(7 * k, 19 * k));
            p.MoveTo(new Vector2(17 * k, 5 * k));
            p.LineTo(new Vector2(17 * k, 19 * k));
            p.Stroke();
        }

        /// <summary>Mostra o saldo, a data e o cantinho; <paramref name="early"/> esconde tudo (HTML: gwHudCedo).</summary>
        public void Show(int coins, string unit, string date, bool folded, bool early)
        {
            if (_root == null) OnEnable();
            if (_root == null) return;
            _root.EnableInClassList(EarlyClass, early);
            _count.text = coins.ToString();
            _unit.text = unit ?? "";
            _dateText.text = date ?? "";
            _date.EnableInClassList(FoldClass, folded);
        }

        /// <summary>Clica a pílula da data (como o clique do HTML), para os testes.</summary>
        internal void ClickDate() => DateClicked?.Invoke();

        private void OnDateClick(ClickEvent e)
        {
            e.StopPropagation(); // HTML: e.stopPropagation(), o clique não chega à cena
            DateClicked?.Invoke();
        }

        private static void DrawCoin(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.width;
            if (size <= 0) return;
            var p = ctx.painter2D;
            var c = new Vector2(size / 2, size / 2);
            p.fillColor = CoinRing;
            p.BeginPath();
            p.Arc(c, size / 2, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
            p.fillColor = Coin;
            p.BeginPath();
            p.Arc(c, size / 2 - size * 0.14f, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
        }

        // HTML: border-width 0 0 9px 9px com as cores transparent transparent #e9dcb8 #8a6a3a: a borda esquerda é o
        // triângulo de cima à esquerda e a de baixo o de baixo à direita.
        private static void DrawFold(MeshGenerationContext ctx)
        {
            var w = ctx.visualElement.layout.width;
            if (w <= 0) return;
            var p = ctx.painter2D;
            p.fillColor = FoldShadow;
            p.BeginPath();
            p.MoveTo(new Vector2(0, 0));
            p.LineTo(new Vector2(w, 0));
            p.LineTo(new Vector2(0, w));
            p.ClosePath();
            p.Fill();
            p.fillColor = FoldPaper;
            p.BeginPath();
            p.MoveTo(new Vector2(w, 0));
            p.LineTo(new Vector2(w, w));
            p.LineTo(new Vector2(0, w));
            p.ClosePath();
            p.Fill();
        }
    }
}
