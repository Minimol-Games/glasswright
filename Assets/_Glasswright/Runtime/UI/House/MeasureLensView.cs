using Glasswright.Core.House;
using Glasswright.Core.Windows;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C09 · a lupa redonda à esquerda da medição: a fita, a régua ou a vara de perto, a marca de latão, a aresta da
    /// janela e o número. Desenhada nas medidas do canvas de 420 × 420 do HTML. HTML: #lupa, B0 e GWlupaVara.
    /// </summary>
    public sealed class MeasureLensView : MonoBehaviour
    {
        private const string HiddenClass = "gw-lupa--oculta";
        private const float Size = (float)LensReading.CanvasSize;

        // Da linha de base ao topo da caixa do Label: a ascendente da Cormorant Garamond.
        private const float Ascent = 0.924f;

        private static readonly Color Linen = Hex(0xe6d9b8);
        private static readonly Color Boxwood = Hex(0xdcb874);
        private static readonly Color Weave = new Color(110 / 255f, 86 / 255f, 48 / 255f, 0.13f);
        private static readonly Color Stitch = Hex(0xa8322a);
        private static readonly Color Ink = Hex(0x2a2118);
        private static readonly Color Brass = Hex(0xc9a24a);
        private static readonly Color BrassLight = Hex(0xe8cf86);
        private static readonly Color BrassBent = Hex(0x8d8676);
        private static readonly Color BrassBentLight = Hex(0xb3ad9d);
        private static readonly Color BrassLit = Hex(0xffe9a0);
        private static readonly Color BrassLitLight = Hex(0xfff6cf);
        private static readonly Color Pencil = Hex(0x4b5566);

        [SerializeField] private UIDocument _document;

        [Tooltip("O nome curto de cada cota, na ordem do DimensionKind (HTML: q.rot).")]
        [SerializeField] private LocalizedString[] _names = new LocalizedString[5];

        [Tooltip("e8d9c3ac: \"fita torta\"")]
        [SerializeField] private LocalizedString _bentTape;

        [Tooltip("2514c3c2: \"o giz deita na pedra\"")]
        [SerializeField] private LocalizedString _onTheStone;

        [Tooltip("\"faltou ›\"")]
        [SerializeField] private LocalizedString _missShort;

        [Tooltip("\"‹ passou\"")]
        [SerializeField] private LocalizedString _missPast;

        private VisualElement _root;
        private VisualElement _canvas;
        private Label _value;
        private Label _name;
        private Label _miss;
        private readonly Label[] _numbers = new Label[4];
        private readonly int[] _numberValues = { -1, -1, -1, -1 };
        private LensReading _lens;
        private int _valueShown = -1;

        /// <summary>A lupa está na tela.</summary>
        public bool Shown => _root != null && !_root.ClassListContains(HiddenClass);
        internal string ValueText => _value?.text;
        internal string NameText => _name?.text;
        internal string MissText => _miss != null && _miss.style.display != DisplayStyle.None ? _miss.text : "";

        private void OnEnable()
        {
            var doc = _document != null ? _document.rootVisualElement : null;
            if (doc == null) return;
            _root = doc.Q("lupa");
            _canvas = doc.Q("lupa-canvas");
            _value = doc.Q<Label>("lupa-valor");
            _name = doc.Q<Label>("lupa-nome");
            _miss = doc.Q<Label>("lupa-risco");
            for (var i = 0; i < _numbers.Length; i++) _numbers[i] = doc.Q<Label>("lupa-numero-" + (i + 1));
            _canvas.generateVisualContent += Draw;
        }

        private void OnDisable()
        {
            if (_canvas != null) _canvas.generateVisualContent -= Draw;
        }

        /// <summary>Mostra a leitura do instrumento (HTML: Oe.lupa(!0) e o desenho).</summary>
        public void Show(LensReading lens)
        {
            if (_root == null) return;
            _lens = lens;
            _root.RemoveFromClassList(HiddenClass);
            if (_valueShown != lens.RoundedReading)
            {
                _valueShown = lens.RoundedReading;
                _value.text = _valueShown + " cm";
            }
            var compass = lens.Tool == MeasuringTool.BeamCompass;
            _name.text = (lens.Bent ? _bentTape : compass && lens.Touching ? _onTheStone : _names[(int)lens.Kind]).GetLocalizedString();
            _miss.style.display = lens.HasMiss ? DisplayStyle.Flex : DisplayStyle.None;
            if (lens.HasMiss) _miss.text = (lens.MissShort ? _missShort : _missPast).GetLocalizedString();
            PlaceNumbers();
            _canvas.MarkDirtyRepaint();
        }

        /// <summary>Esconde a lupa ao sair da medição (HTML: Oe.clear).</summary>
        public void Hide() => _root?.AddToClassList(HiddenClass);

        // HTML: 64 px de 10 em 10 (base em 258), 34 px nos de 5 (base em 250).
        private void PlaceNumbers()
        {
            var used = 0;
            for (var cm = _lens.FirstTick; cm <= _lens.LastTick; cm++)
            {
                if (cm % 5 != 0 || used >= _numbers.Length) continue;
                var label = _numbers[used];
                var ten = cm % 10 == 0;
                if (_numberValues[used] != cm)
                {
                    _numberValues[used] = cm;
                    label.text = cm.ToString();
                    label.style.fontSize = ten ? 64 : 34;
                    label.style.top = ten ? 258 - Ascent * 64 : 250 - Ascent * 34;
                }
                label.style.left = (float)_lens.XOf(cm) - 60;
                label.style.display = DisplayStyle.Flex;
                used++;
            }
            for (; used < _numbers.Length; used++) _numbers[used].style.display = DisplayStyle.None;
        }

        private void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var tape = _lens.Tool == MeasuringTool.Tape;
            Fill(p, 0, 150, 264, 120, tape ? Linen : Boxwood);
            p.strokeColor = Weave;
            p.lineWidth = 1;
            p.BeginPath();
            for (var y = 152; y < 270; y += 4) Line(p, 0, y + 0.5f, 264, y + 0.5f);
            var x0 = _lens.XOf(0);
            if (_lens.Tool != MeasuringTool.BeamCompass)
                for (var x = Wrap(x0, 5); x < 264; x += 5) Line(p, x + 0.5f, 150, x + 0.5f, 270);
            p.Stroke();
            if (tape)
                for (var x = Wrap(x0, 16); x < 264; x += 16) Fill(p, x, 153, 9, 3, Stitch);
            for (var cm = _lens.FirstTick; cm <= _lens.LastTick; cm++)
            {
                var ten = cm % 10 == 0;
                Fill(p, (float)_lens.XOf(cm) - (ten ? 2 : 1), 160, ten ? 4 : 2, ten ? 52 : cm % 5 == 0 ? 38 : 24, Ink);
            }
            if (_lens.HasEdge) DrawEdge(p, (float)_lens.EdgeX, _lens.StoneEdge);
            if (_lens.HasMiss && _lens.MissX > 6 && _lens.MissX < Size - 6)
                Fill(p, (float)_lens.MissX - 1.5f, 124, 3, 172, Pencil);
            var lit = _lens.Touching;
            var mark = lit ? BrassLit : _lens.Bent ? BrassBent : Brass;
            Fill(p, 246, 112, 8, 196, mark);
            Fill(p, 238, 108, 24, 12, mark);
            if (_lens.Tool != MeasuringTool.BeamCompass)
                Fill(p, 248, 118, 2, 184, lit ? BrassLitLight : _lens.Bent ? BrassBentLight : BrassLight);
        }

        // HTML: a moldura de madeira, ou a pedra da imposta e do vértice (v9 G-19).
        private static void DrawEdge(Painter2D p, float x, bool stone)
        {
            Fill(p, x, 118, Size - x, 184, stone ? Hex(0x6b6e73) : Hex(0x6f4a2a));
            for (var g = 0; g < 6; g++) Fill(p, x, 130 + g * 28, Size - x, 6, stone ? Hex(0x80848a) : Hex(0x8a6038));
            Fill(p, x - 3, 118, 4, 184, stone ? Hex(0xc9cbcf) : Hex(0xe2b87c));
        }

        private static float Wrap(double x, int step) => (float)((x % step + step) % step);

        private static void Fill(Painter2D p, float x, float y, float w, float h, Color c)
        {
            if (w <= 0) return;
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(new Vector2(x, y));
            p.LineTo(new Vector2(x + w, y));
            p.LineTo(new Vector2(x + w, y + h));
            p.LineTo(new Vector2(x, y + h));
            p.ClosePath();
            p.Fill();
        }

        private static void Line(Painter2D p, float x1, float y1, float x2, float y2)
        {
            p.MoveTo(new Vector2(x1, y1));
            p.LineTo(new Vector2(x2, y2));
        }

        private static Color Hex(int rgb) =>
            new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
    }
}
