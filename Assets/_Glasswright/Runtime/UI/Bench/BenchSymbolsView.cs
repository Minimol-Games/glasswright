using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// H · os símbolos de cor sobre as peças soltas (HTML: _desenharPeca com r.simbolos: strokeText e fillText de ●, ▲,
    /// ■, ◆, ★ e ✚ em 700 26px, contorno rgba(19, 17, 27, ,85) de 5 px e miolo #FFF3D6). Desenhados como formas no
    /// Painter2D, no tamanho aproximado de cada glifo, para não depender da fonte ter os caracteres.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class BenchSymbolsView : MonoBehaviour, IBenchSymbols
    {
        [SerializeField] private UIDocument _document;

        private VisualElement _root, _stage;
        private readonly List<(Vector2 At, ColorSymbol Symbol)> _shown = new List<(Vector2, ColorSymbol)>();
        private float _scale = 1;

        /// <summary>Quantos símbolos estão desenhados (para os testes).</summary>
        public int Count => _shown.Count;

        /// <summary>Os símbolos desenhados (para os testes).</summary>
        public IReadOnlyList<(Vector2 At, ColorSymbol Symbol)> Shown => _shown;

        private void OnEnable()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _root = _document.rootVisualElement?.Q("simbolos-root");
            if (_root == null) return;
            _stage = _root.Q("simbolos-stage");
            _stage.generateVisualContent += Draw;
            _root.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        }

        private void OnDisable()
        {
            if (_stage != null) _stage.generateVisualContent -= Draw;
        }

        /// <inheritdoc />
        public void Show(IReadOnlyList<(double2 At, ColorSymbol Symbol)> symbols, float scale)
        {
            if (_shown.Count == 0 && (symbols == null || symbols.Count == 0)) return;
            _shown.Clear();
            if (symbols != null)
                foreach (var (at, symbol) in symbols)
                    _shown.Add((new Vector2((float)at.x, (float)at.y), symbol));
            _scale = scale;
            _stage?.MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext ctx)
        {
            if (_shown.Count == 0) return;
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            var size = (float)ColorSymbols.Size * _scale;
            var s = ColorSymbols.StrokeRgb;
            var f = ColorSymbols.FillRgb;
            var stroke = new Color(s.x / 255f, s.y / 255f, s.z / 255f, (float)ColorSymbols.StrokeAlpha);
            var fill = new Color(f.x / 255f, f.y / 255f, f.z / 255f);
            p.lineWidth = (float)ColorSymbols.StrokeWidth * _scale;
            // HTML: strokeText e depois fillText em cada peça, na ordem do desenho.
            foreach (var (at, symbol) in _shown)
            {
                p.strokeColor = stroke;
                Shape(p, at, symbol, size);
                p.Stroke();
                p.fillColor = fill;
                Shape(p, at, symbol, size);
                p.Fill();
            }
        }

        // As medidas de cada glifo, em frações do corpo (as de uma fonte de símbolos comum).
        private static void Shape(Painter2D p, Vector2 c, ColorSymbol symbol, float size)
        {
            p.BeginPath();
            switch (symbol)
            {
                case ColorSymbol.Circle:
                    p.Arc(c, size * .3f, 0, 360);
                    break;
                case ColorSymbol.Triangle:
                {
                    var h = size * .36f;
                    Poly(p, c, new[] { new Vector2(0, -h), new Vector2(h * 1.07f, h * .8f), new Vector2(-h * 1.07f, h * .8f) });
                    break;
                }
                case ColorSymbol.Square:
                {
                    var h = size * .29f;
                    Poly(p, c, new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) });
                    break;
                }
                case ColorSymbol.Diamond:
                {
                    var h = size * .36f;
                    Poly(p, c, new[] { new Vector2(0, -h), new Vector2(h, 0), new Vector2(0, h), new Vector2(-h, 0) });
                    break;
                }
                case ColorSymbol.Star:
                {
                    var r = size * .4f;
                    var pts = new Vector2[10];
                    for (var i = 0; i < 10; i++)
                    {
                        var a = Mathf.PI * (i / 5f - .5f);
                        var k = i % 2 == 0 ? r : r * .42f;
                        pts[i] = new Vector2(Mathf.Cos(a) * k, Mathf.Sin(a) * k);
                    }
                    Poly(p, c, pts);
                    break;
                }
                default:
                {
                    var h = size * .38f;
                    var w = h * .36f;
                    Poly(p, c, new[]
                    {
                        new Vector2(-w, -h), new Vector2(w, -h), new Vector2(w, -w), new Vector2(h, -w),
                        new Vector2(h, w), new Vector2(w, w), new Vector2(w, h), new Vector2(-w, h),
                        new Vector2(-w, w), new Vector2(-h, w), new Vector2(-h, -w), new Vector2(-w, -w),
                    });
                    break;
                }
            }
        }

        private static void Poly(Painter2D p, Vector2 c, Vector2[] pts)
        {
            p.MoveTo(c + pts[0]);
            for (var i = 1; i < pts.Length; i++) p.LineTo(c + pts[i]);
            p.ClosePath();
        }

        // A tela lógica de 1920 × 1080 cabe na janela (como as barras da mesa).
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
