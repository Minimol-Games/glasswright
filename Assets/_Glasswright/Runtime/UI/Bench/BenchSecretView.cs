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
    /// D11 · o segredo do vitral na tela (HTML: fs e ftx_papelzinho): a cintilação sobre o motivo (um halo de raio
    /// 1,1 · Z que some para fora e a estrela de quatro pontas de raio Z) e os papeizinhos da dica e do achado,
    /// presos pelo ponto de baixo, no meio. O papel aparece e some sem a animação. O palco de 1920 × 1080 px lógicos
    /// fica no centro do painel, como a mesa.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchSecretView : MonoBehaviour, IBenchSecret
    {
        // HTML: fs, rgba(255,240,196) no halo (,55 · O no centro) e rgba(255,248,226) na estrela (,9 · O).
        private static readonly Color Glow = new Color32(255, 240, 196, 255);
        private static readonly Color Star = new Color32(255, 248, 226, 255);
        private const float GlowAlpha = .55f, StarAlpha = .9f, GlowReach = 1.1f, StarWaist = .14f;
        private const int GlowSegments = 32;

        [SerializeField] private UIDocument _document;
        [SerializeField] private LocalizedStringTable _texts;

        private VisualElement _root, _stage, _twinkle, _layer;
        private StringTable _table;
        private float _size, _alpha;
        private readonly List<string> _shown = new List<string>();

        /// <summary>Para os testes: os textos dos papéis à vista.</summary>
        public IReadOnlyList<string> ShownTexts => _shown;

        /// <summary>Para os testes: o alfa da cintilação (0 apagada).</summary>
        public float TwinkleAlpha => _alpha;

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("segredo-root");
            if (_root == null) return;
            _stage = _root.Q("segredo-stage");
            _layer = _root.Q("camada-papeis");
            _twinkle = _root.Q("segredo-brilho");
            _twinkle.generateVisualContent += DrawTwinkle;
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged += OnTable;
        }

        private void OnDisable()
        {
            if (_texts != null && !_texts.IsEmpty) _texts.TableChanged -= OnTable;
            if (_twinkle != null) _twinkle.generateVisualContent -= DrawTwinkle;
        }

        private void OnTable(StringTable table) => _table = table;

        /// <inheritdoc />
        public string Text(string key, params object[] args) => _table?.GetEntry(key)?.GetLocalizedString(args);

        /// <inheritdoc />
        public void ShowTwinkle(Vector2 center, float size, float alpha)
        {
            if (_root == null) OnEnable();
            if (_twinkle == null) return;
            if (alpha <= 0)
            {
                if (_alpha > 0) _twinkle.style.display = DisplayStyle.None;
                _alpha = 0;
                return;
            }
            var box = size * GlowReach * 2;
            _twinkle.style.display = DisplayStyle.Flex;
            _twinkle.style.left = center.x - box / 2;
            _twinkle.style.top = center.y - box / 2;
            _twinkle.style.width = box;
            _twinkle.style.height = box;
            if (!Mathf.Approximately(_size, size) || !Mathf.Approximately(_alpha, alpha)) _twinkle.MarkDirtyRepaint();
            _size = size;
            _alpha = alpha;
        }

        /// <inheritdoc />
        public void ShowNotes(IReadOnlyList<TablePaperNote> notes)
        {
            if (_root == null) OnEnable();
            if (_layer == null) return;
            var count = notes?.Count ?? 0;
            if (count == _shown.Count)
            {
                var same = true;
                for (var i = 0; i < count && same; i++) same = notes[i].Text == _shown[i];
                if (same) return;
            }
            _layer.Clear();
            _shown.Clear();
            for (var i = 0; i < count; i++)
            {
                var n = notes[i];
                var paper = new Label(n.Text) { pickingMode = PickingMode.Ignore };
                paper.AddToClassList("ftx-papel");
                paper.style.left = (float)n.At.x;
                paper.style.top = (float)n.At.y;
                paper.style.translate = new Translate(Length.Percent(-50), Length.Percent(-100));
                _layer.Add(paper);
                _shown.Add(n.Text);
            }
        }

        // HTML: fs, o halo radial e os dois losangos (meia largura ,14 · Z, meia altura Z) em volta do centro.
        private void DrawTwinkle(MeshGenerationContext ctx)
        {
            if (_alpha <= 0) return;
            var z = _size;
            var c = new Vector2(z * GlowReach, z * GlowReach);
            var mesh = ctx.Allocate(GlowSegments + 1, GlowSegments * 3);
            var inner = Glow;
            inner.a = GlowAlpha * _alpha;
            var outer = Glow;
            outer.a = 0;
            mesh.SetNextVertex(new Vertex { position = new Vector3(c.x, c.y, Vertex.nearZ), tint = inner });
            for (var i = 0; i < GlowSegments; i++)
            {
                var a = i * Mathf.PI * 2 / GlowSegments;
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * z * GlowReach;
                mesh.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = outer });
            }
            for (var i = 0; i < GlowSegments; i++)
            {
                mesh.SetNextIndex(0);
                mesh.SetNextIndex((ushort)(1 + (i + 1) % GlowSegments));
                mesh.SetNextIndex((ushort)(1 + i));
            }

            var p2 = ctx.painter2D;
            var star = Star;
            star.a = StarAlpha * _alpha;
            p2.fillColor = star;
            foreach (var (w, h) in new[] { (z * StarWaist, z), (z, z * StarWaist) })
            {
                p2.BeginPath();
                p2.MoveTo(c + new Vector2(0, -h));
                p2.LineTo(c + new Vector2(w, 0));
                p2.LineTo(c + new Vector2(0, h));
                p2.LineTo(c + new Vector2(-w, 0));
                p2.ClosePath();
                p2.Fill();
            }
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
