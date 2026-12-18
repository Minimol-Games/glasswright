using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D11 · os avisos do canto da mesa (HTML: #camada-avisos, .aviso e g2): um bilhete de papel por aviso à vista, com
    /// o ícone do HTML desenhado em 30 × 30 e o texto. O aviso que está saindo some na hora (sem a animação). O palco
    /// de 1920 × 1080 px lógicos fica no centro do painel, como a mesa.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchNoticesView : MonoBehaviour, IBenchNotices
    {
        private static readonly Color IconColor = new Color32(0x9A, 0x6A, 0x1E, 0xFF); // HTML: .aviso svg (papel)

        [SerializeField] private UIDocument _document;
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage, _layer;
        private StringTable _table;
        private readonly List<string> _shown = new List<string>();

        /// <summary>Para os testes: os textos à vista, de cima para baixo.</summary>
        public IReadOnlyList<string> ShownTexts => _shown;

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("avisos-root");
            if (_root == null) return;
            _stage = _root.Q("avisos-stage");
            _layer = _root.Q("camada-avisos");
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
        }

        private void OnDisable()
        {
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
        }

        private void OnTable(StringTable table) => _table = table;

        /// <inheritdoc />
        public string Text(string key, params object[] args) => _table?.GetEntry(key)?.GetLocalizedString(args);

        /// <inheritdoc />
        public void Show(IReadOnlyList<TableNotice> notices)
        {
            if (_root == null) OnEnable();
            if (_layer == null) return;
            _layer.Clear();
            _shown.Clear();
            if (notices == null) return;
            foreach (var n in notices)
            {
                if (n.Leaving) continue;
                var card = new VisualElement { pickingMode = PickingMode.Ignore };
                card.AddToClassList("aviso");
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("aviso__ic");
                var kind = n.Icon;
                icon.generateVisualContent += ctx => DrawIcon(ctx, kind);
                var text = new Label(n.Text) { pickingMode = PickingMode.Ignore };
                text.AddToClassList("aviso__texto");
                card.Add(icon);
                card.Add(text);
                _layer.Add(card);
                _shown.Add(n.Text);
            }
        }

        // D11 · HTML: le.selo, a roseta de 16 pontas do selo de latão (M16 3l3 3.5 4.5-.8 … z), em coordenadas absolutas.
        private static readonly Vector2[] Seal =
        {
            new Vector2(16, 3), new Vector2(19, 6.5f), new Vector2(23.5f, 5.7f), new Vector2(24.3f, 10.2f),
            new Vector2(28, 13), new Vector2(25.8f, 16.4f), new Vector2(28, 20), new Vector2(24.3f, 22.8f),
            new Vector2(23.5f, 27.3f), new Vector2(19, 26.5f), new Vector2(16, 30), new Vector2(13, 26.5f),
            new Vector2(8.5f, 27.3f), new Vector2(7.7f, 22.8f), new Vector2(4, 20), new Vector2(6.2f, 16.4f),
            new Vector2(4, 13), new Vector2(7.7f, 10.2f), new Vector2(8.5f, 5.7f), new Vector2(13, 6.5f),
        };

        // HTML: g2, viewBox 32 × 32 em 30 px, traço 2 com pontas redondas; "girar", "selo" e "info" (le.girar, le.selo,
        // le.info).
        private static void DrawIcon(MeshGenerationContext ctx, string kind)
        {
            var p = ctx.painter2D;
            const float k = 30f / 32f;
            p.strokeColor = IconColor;
            p.lineWidth = 2 * k;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            Vector2 P(float x, float y) => new Vector2(x * k, y * k);
            if (kind == "girar")
            {
                // M24 12 a9 9 0 1 0 1.5 7: o arco grande de raio 9 em volta de (16,68; 17,23), no sentido anti-horário.
                p.BeginPath();
                p.Arc(P(16.68f, 17.23f), 9 * k, new Angle(-35.53f), new Angle(11.35f), ArcDirection.CounterClockwise);
                p.Stroke();
                p.BeginPath();
                p.MoveTo(P(25, 5));
                p.LineTo(P(25, 12));
                p.LineTo(P(18, 12));
                p.Stroke();
                return;
            }
            if (kind == "selo")
            {
                p.BeginPath();
                p.MoveTo(P(Seal[0].x, Seal[0].y));
                for (var i = 1; i < Seal.Length; i++) p.LineTo(P(Seal[i].x, Seal[i].y));
                p.ClosePath();
                p.Stroke();
                return;
            }

            p.BeginPath();
            p.Arc(P(16, 16), 11 * k, new Angle(0), new Angle(360));
            p.Stroke();
            p.BeginPath();
            p.MoveTo(P(16, 14));
            p.LineTo(P(16, 22));
            p.MoveTo(P(16, 10));
            p.LineTo(P(16, 10.5f));
            p.Stroke();
        }

        private void Fit()
        {
            var size = _root.layout.size;
            if (size.x <= 0 || size.y <= 0) return;
            var k = Mathf.Min(size.x / 1920f, size.y / 1080f);
            _stage.style.scale = new Scale(new Vector3(k, k, 1));
            _stage.style.left = (size.x - 1920 * k) / 2;
            _stage.style.top = (size.y - 1080 * k) / 2;
        }
    }
}
