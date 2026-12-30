using System;
using System.Globalization;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E13 · a primeira página da Gazeta de Merrowby, que toma a tela na manhã de um título novo. Só tem uma saída, o
    /// "Guardar o recorte" (clique, Enter, Espaço ou A). HTML: GW94.gazeta e GW94.gzHtml.
    /// </summary>
    public sealed class GazetteView : MonoBehaviour
    {
        private const string HiddenClass = "gw-gazeta--oculto";
        private const float EngravingWidth = 232;
        private const float EngravingHeight = 250;

        private static readonly Color Hatch = new Color32(36, 26, 18, 74);
        private static readonly Color CrossHatch = new Color32(36, 26, 18, 34);
        private static readonly Color Ink = new Color32(36, 26, 18, 255);

        [SerializeField] private UIDocument _document;

        [Tooltip("O glifo da tecla A.")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        [Tooltip("Segundos até o botão aceitar o toque (HTML: 0,7 s no movimento reduzido).")]
        [SerializeField] private float _buttonDelay = 0.7f;

        private VisualElement _screen;
        private Button _button;
        private Action _keep;
        private float _readyAt;
        private bool _pad;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O texto de um rótulo pelo nome no UXML (testes).</summary>
        internal string TextOf(string name) => _screen.Q<Label>(name).text;

        private bool Ready => Shown && Time.unscaledTime >= _readyAt;

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("gaz-tela");
            _button = root.Q<Button>("gaz-guardar");
            _button.clicked += Keep;
            _screen.generateVisualContent += NewsPaper.DrawVeil;
            // HTML: o box-shadow de .gw94Gz e .extra.
            var sheet = root.Q(className: "gw-gazeta__folha");
            sheet.generateVisualContent += NewsPaper.DrawSheet;
            PaperShadow.Under(sheet, new Vector2(0, 26), 70, 0.65f);
            PaperShadow.Under(root.Q("gaz-extra"), new Vector2(0, 2), 6, 0.35f);
            root.Q("gaz-trama").generateVisualContent += DrawHatching;
            root.Q("gaz-fio").generateVisualContent += DrawRule;
        }

        public void Show(GazettePage page, bool pad, Action keep)
        {
            if (_screen == null) OnEnable();
            _keep = keep;
            _pad = pad;
            _readyAt = Time.unscaledTime + _buttonDelay;
            Set("gaz-extra", page.Extra);
            Set("gaz-nome", Caps(page.Name));
            Set("gaz-lema", page.Motto);
            Set("gaz-cidade", Caps(page.Town));
            Set("gaz-data", Caps(page.Date));
            Set("gaz-preco", Caps(page.Price));
            Set("gaz-ante", Caps(page.Kicker));
            Set("gaz-manchete", page.Headline);
            Set("gaz-abre", page.Opening);
            Set("gaz-fala", page.Quote);
            Set("gaz-titulo-cab", Caps(page.TitleHeading));
            Set("gaz-titulo", page.TitleName);
            Set("gaz-legenda", page.EngravingCaption);
            Set("gaz-guardar-texto", page.Button);
            var figure = _screen.Q("gaz-figura");
            figure.style.display = page.Engraving != null ? DisplayStyle.Flex : DisplayStyle.None;
            var picture = _screen.Q("gaz-gravura");
            picture.style.backgroundImage = page.Engraving != null ? Background.FromRenderTexture(page.Engraving) : default;
            if (page.Engraving != null)
            {
                var size = page.EngravingSize * Mathf.Min(EngravingWidth / page.EngravingSize.x, EngravingHeight / page.EngravingSize.y);
                picture.style.width = size.x;
                picture.style.height = size.y;
            }
            var notes = _screen.Q("gaz-notas");
            notes.Clear();
            foreach (var note in page.Notes)
            {
                var label = new Label(note) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("gw-gazeta__texto");
                label.AddToClassList("gw-gazeta__nota");
                notes.Add(label);
            }
            _button.style.visibility = Visibility.Hidden;
            ShowKey();
            _screen.RemoveFromClassList(HiddenClass);
        }

        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            _screen.Q("gaz-gravura").style.backgroundImage = default;
            _keep = null;
        }

        private void Update()
        {
            if (!Ready) return;
            _button.style.visibility = Visibility.Visible;
            var k = Keyboard.current;
            var pad = Gamepad.current;
            var byPad = pad != null && pad.buttonSouth.wasPressedThisFrame;
            if (byPad || k != null && k.anyKey.wasPressedThisFrame)
            {
                _pad = byPad;
                ShowKey();
            }
            if (byPad || k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                Keep();
        }

        private void Keep()
        {
            if (Ready) _keep?.Invoke();
        }

        private void ShowKey()
        {
            foreach (var g in _glyphs)
                if (g.Id == "A") Set("gaz-guardar-tecla", g.Text(_pad));
        }

        private void Set(string name, string text) => _screen.Q<Label>(name).text = text ?? "";

        // HTML: text-transform: uppercase.
        private static string Caps(string text) => text?.ToUpper(CultureInfo.InvariantCulture);

        // HTML: .grav:after, os dois riscados da gravura.
        private static void DrawHatching(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.contentRect.size;
            if (!RecordCatalogueArt.IsDrawable(size)) return;
            Lines(ctx.painter2D, size, 4.4f, Hatch, 1);
            Lines(ctx.painter2D, size, 6.2f, CrossHatch, -1);
        }

        // Diagonais de 45°, cortadas na borda da figura.
        private static void Lines(Painter2D p, Vector2 size, float step, Color color, int slope)
        {
            p.strokeColor = color;
            p.lineWidth = 1;
            p.BeginPath();
            for (var d = step; d < size.x + size.y; d += step)
            {
                var from = new Vector2(Mathf.Max(0, d - size.y), Mathf.Min(d, size.y));
                var to = new Vector2(Mathf.Min(d, size.x), Mathf.Max(0, d - size.x));
                if (slope < 0)
                {
                    from.y = size.y - from.y;
                    to.y = size.y - to.y;
                }
                p.MoveTo(from);
                p.LineTo(to);
            }
            p.Stroke();
        }

        // HTML: .fio, com o ornamento no meio; a folha da fonte vira um losango.
        private static void DrawRule(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.contentRect.size;
            if (!RecordCatalogueArt.IsDrawable(size)) return;
            var p = ctx.painter2D;
            var c = size / 2;
            p.strokeColor = p.fillColor = Ink;
            p.lineWidth = 1;
            p.BeginPath();
            p.MoveTo(new Vector2(0, c.y));
            p.LineTo(new Vector2(c.x - 14, c.y));
            p.MoveTo(new Vector2(c.x + 14, c.y));
            p.LineTo(new Vector2(size.x, c.y));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(new Vector2(c.x - 6, c.y));
            p.LineTo(new Vector2(c.x, c.y - 5));
            p.LineTo(new Vector2(c.x + 6, c.y));
            p.LineTo(new Vector2(c.x, c.y + 5));
            p.ClosePath();
            p.Fill();
        }
    }
}
