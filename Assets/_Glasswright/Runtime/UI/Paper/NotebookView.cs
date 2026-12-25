using System;
using System.Collections.Generic;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E07 · o caderno da oficina, aberto em duas folhas sobre a mesa escura: a página Hoje, com o passo de agora, o
    /// vidro que falta, o que vem depois, o que está a caminho, as encomendas abertas e o saldo da lata. O foco começa no
    /// botão do passo; ↑↓ trocam em roda, Enter, Espaço e A escolhem, Esc e B fecham. HTML: GWL8, SCR.cad (pgHoje).
    /// </summary>
    public sealed class NotebookView : MonoBehaviour
    {
        private const string HiddenClass = "gw-cad--oculto";
        private const string ButtonFocusClass = "gw-cad__botao--foco";
        private const string RowFocusClass = "gw-cad__linha--foco";
        private const string ArrowKeys = "\u2191\u2193";
        private const int NowIndex = -1;

        // HTML: radial-gradient(1200px 700px at 40% 45%, #4a321f, #2b1c11 55%, #170f09).
        private static readonly Color DeskLight = new Color32(74, 50, 31, 255);
        private static readonly Color DeskMiddle = new Color32(43, 28, 17, 255);
        private static readonly Color DeskDark = new Color32(23, 15, 9, 255);

        // HTML: inset 22px 0 26px -18px rgba(60,40,20,.5), a sombra da lombada.
        private static readonly Color Gutter = new Color(60 / 255f, 40 / 255f, 20 / 255f, 0.42f);
        private static readonly Color Ink = new Color32(58, 42, 28, 255);
        private static readonly Color Green = new Color32(63, 90, 69, 255);
        private static readonly Color Eyelet = new Color32(43, 28, 17, 255);
        private static readonly Color EyeletRing = new Color32(184, 138, 58, 255);
        private const float GutterWidth = 26f;
        private const int DeskSegments = 48;

        [SerializeField] private UIDocument _document;

        [Tooltip("O glifo das teclas A e B no teclado e no gamepad (HTML: KEY).")]
        [SerializeField] private HudKeyGlyph[] _glyphs = new HudKeyGlyph[0];

        private VisualElement _screen;
        private Button _button;
        private VisualElement _hint;
        private readonly List<VisualElement> _later = new List<VisualElement>();
        private readonly List<int> _focusable = new List<int>();
        private NotebookToday _today;
        private Action _onStep;
        private Action<int> _onLater;
        private int _focus;
        private bool _pad;
        private int _shownFrame = -1;

        public bool Shown => _screen != null && !_screen.ClassListContains(HiddenClass);

        /// <summary>O caderno fechou (antes da escolha correr).</summary>
        public event Action Closed;

        internal NotebookToday Today => _today;

        /// <summary>O texto de um rótulo pelo nome no UXML, ou null escondido (testes).</summary>
        internal string TextOf(string name)
        {
            var label = _screen.Q<Label>(name);
            return label.style.display == DisplayStyle.None ? null : label.text;
        }

        /// <summary>O que está em foco: −1 é o passo de agora, 0 e 1 as linhas de "Depois"; null sem nada (testes).</summary>
        internal int? Focused => _focusable.Count > 0 ? _focusable[_focus] : (int?)null;

        internal string HintText { get; private set; }

        private void OnEnable()
        {
            var root = _document != null ? _document.rootVisualElement : null;
            if (root == null) return;
            _screen = root.Q("cad-tela");
            _hint = root.Q("cad-dica");
            _button = root.Q<Button>("cad-ir");
            _button.clicked += ChooseStep;
            root.Q<Button>("cad-fechar").clicked += Close;
            _screen.generateVisualContent += DrawDesk;
            root.Q("cad-esq").generateVisualContent += ctx => DrawGutter(ctx, true);
            root.Q("cad-dir").generateVisualContent += ctx => DrawGutter(ctx, false);
        }

        /// <summary>Abre o caderno na página Hoje. O caderno fecha antes de qualquer escolha.</summary>
        public void Show(NotebookToday today, bool pad, Action onStep, Action<int> onLater)
        {
            if (_screen == null) OnEnable();
            _today = today;
            _onStep = onStep;
            _onLater = onLater;
            _pad = pad;
            _shownFrame = Time.frameCount;
            Fill();
            _focusable.Clear();
            if (today.Button != null) _focusable.Add(NowIndex);
            for (var i = 0; i < today.Later.Count; i++) _focusable.Add(i);
            _focus = 0;
            _screen.RemoveFromClassList(HiddenClass);
            ShowFocus();
        }

        /// <summary>Fecha sem escolher (HTML: sair).</summary>
        public void Close()
        {
            if (!Shown) return;
            _screen.AddToClassList(HiddenClass);
            _onStep = null;
            _onLater = null;
            Closed?.Invoke();
        }

        /// <summary>Aperta o botão do passo de agora.</summary>
        internal void ChooseStep()
        {
            var then = _onStep;
            if (!Shown || _today.Button == null) return;
            Close();
            then?.Invoke();
        }

        /// <summary>Escolhe a linha <paramref name="i"/> de "Depois".</summary>
        internal void ChooseLater(int i)
        {
            var then = _onLater;
            if (!Shown || i < 0 || i >= _today.Later.Count) return;
            Close();
            then?.Invoke(i);
        }

        /// <summary>Passa o foco adiante ou para trás, em roda (HTML: ArrowDown, ArrowUp).</summary>
        internal void MoveFocus(int direction)
        {
            if (!Shown || _focusable.Count == 0) return;
            _focus = (_focus + direction + _focusable.Count) % _focusable.Count;
            ShowFocus();
        }

        private void Update()
        {
            // A tecla que abriu o caderno não escolhe nada no mesmo quadro.
            if (!Shown || Time.frameCount == _shownFrame) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.anyKey.wasPressedThisFrame) SetPad(false);
                if (k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame) Close();
                else if (k.downArrowKey.wasPressedThisFrame) MoveFocus(1);
                else if (k.upArrowKey.wasPressedThisFrame) MoveFocus(-1);
                else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                         k.spaceKey.wasPressedThisFrame) ChooseFocused();
            }
            var pad = Gamepad.current;
            if (pad == null || !Shown) return;
            if (pad.buttonEast.wasPressedThisFrame) Close();
            else if (pad.buttonSouth.wasPressedThisFrame) ChooseFocused();
            else if (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame) MovePad(1);
            else if (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame) MovePad(-1);
        }

        private void MovePad(int direction)
        {
            SetPad(true);
            MoveFocus(direction);
        }

        private void SetPad(bool pad)
        {
            if (_pad == pad) return;
            _pad = pad;
            ShowFocus();
        }

        private void ChooseFocused()
        {
            if (Focused is not { } i) return;
            if (i == NowIndex) ChooseStep();
            else ChooseLater(i);
        }

        private void ShowFocus()
        {
            var at = Focused;
            _button.EnableInClassList(ButtonFocusClass, at == NowIndex);
            for (var i = 0; i < _later.Count; i++) _later[i].EnableInClassList(RowFocusClass, at == i);
            Set("cad-fechar-tecla", Glyph("B"));
            Set("cad-ir-tecla", Glyph("A"));
            _hint.Clear();
            HintText = "";
            if (at != null)
            {
                Hint(ArrowKeys, _today.HintChoose);
                Hint(Glyph("A"), at == NowIndex ? _today.HintStep : _today.HintOpen);
            }
            Hint(Glyph("B"), _today.HintClose);
        }

        private void Hint(string key, string text)
        {
            _hint.Add(NewLabel(key, "gw-cad__tecla"));
            _hint.Add(NewLabel(text, "gw-cad__dica-texto"));
            HintText += (HintText.Length > 0 ? " " : "") + key + " " + text;
        }

        private string Glyph(string id)
        {
            foreach (var g in _glyphs)
            {
                if (g.Id != id) continue;
                var s = _pad ? g.Pad : g.Keyboard;
                return s == null || s.IsEmpty ? id : s.GetLocalizedString();
            }
            return id;
        }

        private void Fill()
        {
            var t = _today;
            Set("cad-fechar-texto", t.Close);
            Set("cad-titulo", t.Title);
            Set("cad-data", Upper(t.Date));
            Set("cad-moedas", t.Coins);
            Set("cad-unidade", t.CoinsUnit);
            Set("cad-na-lata", Upper(t.InTheTin));
            Set("cad-aba-hoje", t.Heading);
            Set("cad-aba-hoje-sub", t.TabLine);

            Set("cad-hoje", t.Heading);
            Set("cad-agora-cab", Upper(t.NowHeading));
            Set("cad-encomenda", Upper(t.OrderCaption));
            Set("cad-passo", t.Step);
            Set("cad-onde", t.Where);
            Set("cad-ir-texto", t.Button);
            Set("cad-detalhe", t.Button == null ? t.Detail : null);
            _button.style.display = t.Button == null ? DisplayStyle.None : DisplayStyle.Flex;

            _screen.Q("cad-vidro").style.display = t.Glass.Count == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            Set("cad-vidro-cab", Upper(t.GlassHeading));
            Set("cad-vidro-nota", t.GlassNote);
            var glass = _screen.Q("cad-vidro-linhas");
            glass.Clear();
            foreach (var r in t.Glass) glass.Add(GlassLine(r));

            Set("cad-depois-cab", t.Later.Count == 0 ? null : Upper(t.LaterHeading));
            var later = _screen.Q("cad-depois");
            later.Clear();
            _later.Clear();
            for (var i = 0; i < t.Later.Count; i++)
            {
                var n = i;
                var row = Line(t.Later[i]);
                row.AddToClassList("gw-cad__linha--clica");
                row.RegisterCallback<ClickEvent>(_ => ChooseLater(n));
                _later.Add(row);
                later.Add(row);
            }
            Set("cad-pe-cab", Upper(t.FootHeading));
            Set("cad-pe", t.FootText);

            Set("cad-caminho-cab", t.ArrivalsHeading);
            Set("cad-caminho-vazio", t.Arrivals.Count == 0 ? t.ArrivalsEmpty : null);
            var arrivals = _screen.Q("cad-caminho");
            arrivals.Clear();
            foreach (var a in t.Arrivals) arrivals.Add(ArrivalLine(a));
            Set("cad-abertas-cab", t.OrdersHeading);
            Set("cad-abertas-vazio", t.Orders.Count == 0 ? t.OrdersEmpty : null);
            var orders = _screen.Q("cad-abertas");
            orders.Clear();
            foreach (var o in t.Orders) orders.Add(Line(o));
            Set("cad-lata-cab", t.TinHeading);
            Set("cad-saldo", t.TinCoins);
            Set("cad-saldo-texto", t.TinLine);
        }

        // Texto null esconde o rótulo.
        private void Set(string name, string text)
        {
            var label = _screen.Q<Label>(name);
            label.text = text ?? "";
            label.style.display = text == null ? DisplayStyle.None : DisplayStyle.Flex;
        }

        // HTML: text-transform: uppercase.
        private static string Upper(string text) => text?.ToUpperInvariant();

        private static Label NewLabel(string text, string className)
        {
            var label = new Label(text ?? "") { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        private static VisualElement GlassLine(NotebookGlassRow r)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("gw-cad__vidro-linha");
            if (r.Settled)
            {
                var tick = new VisualElement { pickingMode = PickingMode.Ignore };
                tick.AddToClassList("gw-cad__visto");
                tick.generateVisualContent += DrawTick;
                row.Add(tick);
            }
            var name = NewLabel(r.Name, "gw-cad__vidro-nome");
            name.EnableInClassList("gw-cad__vidro-nome--falta", !r.Settled);
            row.Add(name);
            row.Add(NewLabel(r.Amount, "gw-cad__vidro-m2"));
            row.Add(NewLabel(r.Status, "gw-cad__vidro-pe"));
            return row;
        }

        private static VisualElement Line(NotebookRow r)
        {
            var row = new VisualElement();
            row.AddToClassList("gw-cad__linha");
            if (r.Icon != NotebookIcon.None)
            {
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("gw-cad__icone");
                icon.generateVisualContent += ctx => DrawIcon(ctx, r.Icon);
                row.Add(icon);
            }
            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("gw-cad__linha-corpo");
            body.Add(NewLabel(r.Title, "gw-cad__linha-titulo"));
            body.Add(NewLabel(r.Line, "gw-cad__linha-sub"));
            row.Add(body);
            if (r.Right != null) row.Add(NewLabel(r.Right, "gw-cad__linha-valor"));
            return row;
        }

        private static VisualElement ArrivalLine(NotebookTag tag)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("gw-cad__etiqueta");
            row.EnableInClassList("gw-cad__etiqueta--chegou", tag.Arrived);
            row.generateVisualContent += DrawTag;
            row.Add(NewLabel(tag.Content, "gw-cad__etiqueta-texto"));
            row.Add(NewLabel(Upper(tag.Line), "gw-cad__etiqueta-linha"));
            return row;
        }

        // A luz da mesa: do centro claro a 40% × 45% até o escuro das bordas, com a cor por vértice.
        private static void DrawDesk(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var centre = new Vector2(size.x * 0.4f, size.y * 0.45f);
            // HTML: a elipse de 1200 × 700 num palco de 1600 × 900.
            var radius = new Vector2(size.x * 0.75f, size.y * 700f / 900f);
            var mesh = ctx.Allocate(1 + DeskSegments * 2, DeskSegments * 9);
            mesh.SetNextVertex(new Vertex { position = new Vector3(centre.x, centre.y, Vertex.nearZ), tint = DeskLight });
            for (var ring = 0; ring < 2; ring++)
            {
                for (var i = 0; i < DeskSegments; i++)
                {
                    var a = i * Mathf.PI * 2 / DeskSegments;
                    var p = centre + Vector2.Scale(radius, new Vector2(Mathf.Cos(a), Mathf.Sin(a))) * (ring == 0 ? 0.55f : 1f);
                    p = Vector2.Max(Vector2.zero, Vector2.Min(size, p));
                    mesh.SetNextVertex(new Vertex
                    {
                        position = new Vector3(p.x, p.y, Vertex.nearZ),
                        tint = ring == 0 ? DeskMiddle : DeskDark,
                    });
                }
            }
            for (var i = 0; i < DeskSegments; i++)
            {
                var j = (i + 1) % DeskSegments;
                Triangle(mesh, 0, 1 + i, 1 + j);
                Triangle(mesh, 1 + i, 1 + DeskSegments + i, 1 + DeskSegments + j);
                Triangle(mesh, 1 + i, 1 + DeskSegments + j, 1 + j);
            }
        }

        private static void DrawGutter(MeshGenerationContext ctx, bool left)
        {
            var size = ctx.visualElement.layout.size;
            if (size.x <= GutterWidth) return;
            var dark = left ? size.x : 0f;
            var clear = left ? size.x - GutterWidth : GutterWidth;
            var none = new Color(Gutter.r, Gutter.g, Gutter.b, 0);
            var x0 = Mathf.Min(dark, clear);
            var x1 = Mathf.Max(dark, clear);
            var mesh = ctx.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(x0, 0, Vertex.nearZ), tint = left ? none : Gutter });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x1, 0, Vertex.nearZ), tint = left ? Gutter : none });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x1, size.y, Vertex.nearZ), tint = left ? Gutter : none });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x0, size.y, Vertex.nearZ), tint = left ? none : Gutter });
            Triangle(mesh, 0, 1, 2);
            Triangle(mesh, 0, 2, 3);
        }

        private static void Triangle(MeshWriteData mesh, int a, int b, int c)
        {
            mesh.SetNextIndex((ushort)a);
            mesh.SetNextIndex((ushort)b);
            mesh.SetNextIndex((ushort)c);
        }

        // HTML: clip-path polygon(16px 0, 100% 0, 100% 100%, 16px 100%, 0 50%) e o ilhó do .tag:before.
        private static void DrawTag(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            var p = ctx.painter2D;
            p.fillColor = ctx.visualElement.resolvedStyle.color;
            p.BeginPath();
            p.MoveTo(new Vector2(16, 0));
            p.LineTo(new Vector2(size.x, 0));
            p.LineTo(size);
            p.LineTo(new Vector2(16, size.y));
            p.LineTo(new Vector2(0, size.y / 2));
            p.ClosePath();
            p.Fill();
            Disc(p, new Vector2(16.5f, size.y / 2), 6.5f, EyeletRing);
            Disc(p, new Vector2(16.5f, size.y / 2), 4.5f, Eyelet);
        }

        private static void Disc(Painter2D p, Vector2 centre, float radius, Color color)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(centre, radius, 0f, 360f);
            p.Fill();
        }

        private static void DrawTick(MeshGenerationContext ctx) =>
            Stroke(ctx, Green, 2.2f, false, new Vector2(1, 8), new Vector2(5, 12), new Vector2(13, 2));

        private static void DrawIcon(MeshGenerationContext ctx, NotebookIcon icon)
        {
            switch (icon)
            {
                case NotebookIcon.Letter:
                    Stroke(ctx, Ink, 1.6f, true, new Vector2(2, 3), new Vector2(20, 3), new Vector2(20, 15), new Vector2(2, 15));
                    Stroke(ctx, Ink, 1.6f, false, new Vector2(2, 3), new Vector2(11, 10), new Vector2(20, 3));
                    break;
                case NotebookIcon.Gallery:
                    Stroke(ctx, Ink, 1.6f, true, new Vector2(11, 1), new Vector2(19, 9), new Vector2(11, 17), new Vector2(3, 9));
                    var p = ctx.painter2D;
                    p.fillColor = Ink;
                    p.BeginPath();
                    p.MoveTo(new Vector2(11, 5));
                    p.LineTo(new Vector2(15, 9));
                    p.LineTo(new Vector2(11, 13));
                    p.LineTo(new Vector2(7, 9));
                    p.ClosePath();
                    p.Fill();
                    break;
                case NotebookIcon.Clock:
                    var c = ctx.painter2D;
                    c.strokeColor = Ink;
                    c.lineWidth = 1.6f;
                    c.BeginPath();
                    c.Arc(new Vector2(11, 9), 7.5f, 0f, 360f);
                    c.Stroke();
                    Stroke(ctx, Ink, 1.6f, false, new Vector2(11, 1.5f), new Vector2(11, 9), new Vector2(18, 9));
                    break;
            }
        }

        private static void Stroke(MeshGenerationContext ctx, Color color, float width, bool closed, params Vector2[] points)
        {
            var p = ctx.painter2D;
            p.strokeColor = color;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(points[0]);
            for (var i = 1; i < points.Length; i++) p.LineTo(points[i]);
            if (closed) p.ClosePath();
            p.Stroke();
        }
    }
}
