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

        /// <summary>O clique na pílula da data (HTML: NV.calPainel(!NV.virarLiberado())).</summary>
        public event Action DateClicked;

        internal bool Shown => _root != null && !_root.ClassListContains(EarlyClass);
        internal string CountText => _count?.text;
        internal string UnitText => _unit?.text;
        internal string DateText => _dateText?.text;
        internal bool Folded => _date != null && _date.ClassListContains(FoldClass);

        private void OnEnable()
        {
            var doc = _document != null ? _document.rootVisualElement : null;
            if (doc == null) return;
            _root = doc.Q("status");
            _count = doc.Q<Label>("status-count");
            _unit = doc.Q<Label>("status-unit");
            _date = doc.Q("status-date");
            _dateText = doc.Q<Label>("status-date-text");
            var coin = doc.Q("status-coin");
            if (coin != null) coin.generateVisualContent += DrawCoin;
            var fold = doc.Q("status-fold");
            if (fold != null) fold.generateVisualContent += DrawFold;
            _date?.RegisterCallback<ClickEvent>(OnDateClick);
        }

        private void OnDisable() => _date?.UnregisterCallback<ClickEvent>(OnDateClick);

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
