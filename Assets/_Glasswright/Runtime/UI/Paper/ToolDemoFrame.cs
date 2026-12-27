using Glasswright.Core.Bench.Tools;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E05, E08 · a moldura de "Como funciona": a demonstração em laço de 5,2 s e o que ela diz em cada parte, na língua do jogo.
    /// Com movimento reduzido fica a figura parada, o instante 0,7. O estilo está em ToolDemo.uss. HTML: paintDemos e label.
    /// </summary>
    internal sealed class ToolDemoFrame
    {
        private const string BoxClass = "gw-demo__legendas";

        // HTML: label em W / 2 + 30, W / 2 − 40 e (W − 96) / 2.
        private const float LocatorShift = 30, ReferenceShift = -40, PilesShift = -48;

        // O aro e o cabo da lupa cabem nesta caixa, com a lente no meio.
        private const float RimBox = 220;

        private readonly VisualElement _frame, _stage, _canvas, _lens, _inside, _rim, _box;
        private readonly IVisualElementScheduledItem _clock;

        private string _demo;
        private string[] _still = new string[0], _steps = new string[0];
        private double _openedAt, _t;
        private int _caption;

        internal ToolDemoFrame(VisualElement frame)
        {
            _frame = frame;
            _stage = Layer(ToolDemoArt.Width, ToolDemoArt.Height);
            _stage.style.transformOrigin = new TransformOrigin(0, 0);
            _canvas = Layer(ToolDemoArt.Width, ToolDemoArt.Height);
            _canvas.generateVisualContent += c => ToolDemoArt.Draw(new ToolDemoBrush(c), _demo, _t);
            _stage.Add(_canvas);

            // A lente é uma janela redonda para o mesmo desenho, ampliado (HTML: clip).
            const float side = ToolDemoArt.LensRadius * 2;
            _lens = Layer(side, side);
            _lens.style.overflow = Overflow.Hidden;
            _lens.style.borderTopLeftRadius = _lens.style.borderTopRightRadius = ToolDemoArt.LensRadius;
            _lens.style.borderBottomLeftRadius = _lens.style.borderBottomRightRadius = ToolDemoArt.LensRadius;
            _inside = Layer(ToolDemoArt.Width, ToolDemoArt.Height);
            _inside.style.transformOrigin = new TransformOrigin(0, 0);
            _inside.style.scale = new Scale(Vector3.one * ToolDemoArt.LensZoom);
            _inside.generateVisualContent += c => ToolDemoArt.Draw(new ToolDemoBrush(c), _demo, _t);
            _lens.Add(_inside);
            _stage.Add(_lens);
            _rim = Layer(RimBox, RimBox);
            _rim.generateVisualContent += c => ToolDemoArt.DrawLensRim(new ToolDemoBrush(c), Vector2.one * RimBox / 2);
            _stage.Add(_rim);
            frame.Insert(0, _stage);

            _box = new VisualElement { pickingMode = PickingMode.Ignore };
            _box.AddToClassList(BoxClass);
            frame.Add(_box);
            frame.RegisterCallback<GeometryChangedEvent>(_ => Fit());
            _clock = frame.schedule.Execute(Tick).Every(16);
            _clock.Pause();
        }

        /// <summary>HTML: red(), o movimento reduzido: a figura fica parada.</summary>
        internal bool ReducedMotion { get; set; }

        /// <summary>A demonstração está andando (para os testes).</summary>
        internal bool Playing => _clock.isActive;

        /// <summary>As legendas à vista (para os testes).</summary>
        internal string Caption => string.Join("|", _box.Query<Label>().ToList().ConvertAll(l => l.text));

        /// <summary>O laço recomeça: a tela abriu (HTML: A.t0).</summary>
        internal void Restart() => _openedAt = Time.unscaledTimeAsDouble;

        /// <summary>
        /// Mostra a demonstração: <paramref name="still"/> é o que diz a figura parada, uma legenda por parte da largura;
        /// <paramref name="steps"/>, o que ela diz em cada passo, vazio quando diz sempre o mesmo.
        /// </summary>
        internal void Show(string demo, Texture2D picture, string[] still, string[] steps)
        {
            _demo = demo;
            _still = still;
            _steps = steps;
            _frame.style.backgroundImage = picture;
            var moves = !ReducedMotion && demo != null;
            var lens = demo == "lupa";
            Display(_stage, moves);
            Display(_lens, lens);
            Display(_rim, lens);
            _box.style.translate = new Translate(demo == "local" ? LocatorShift : demo == "ref" ? ReferenceShift
                : demo == "montes" ? PilesShift : 0, 0);
            _caption = int.MinValue;
            if (!moves)
            {
                _clock.Pause();
                Say(_still);
                return;
            }
            Seek(ToolDemo.At(Time.unscaledTimeAsDouble - _openedAt));
            _canvas.MarkDirtyRepaint();
            _inside.MarkDirtyRepaint();
            _clock.Resume();
        }

        /// <summary>A tela fechou: nada mais é desenhado.</summary>
        internal void Stop() => _clock.Pause();

        /// <summary>Leva a demonstração a um instante do laço, de 0 a 1.</summary>
        internal void Seek(double t)
        {
            _t = t;
            if (_demo == "lupa") MoveLens();
            else _canvas.MarkDirtyRepaint();
            var caption = ToolDemo.Caption(_demo, t);
            if (caption == _caption) return;
            _caption = caption;
            Say(caption < 0 ? new string[0] : _steps.Length > caption ? new[] { _steps[caption] } : _still);
        }

        /// <summary>As legendas de um texto da tabela, separadas por "|".</summary>
        internal static string[] Captions(string text) =>
            string.IsNullOrEmpty(text) ? new string[0] : text.Split('|');

        private void Tick() => Seek(ToolDemo.At(Time.unscaledTimeAsDouble - _openedAt));

        // O desenho não muda: só a lente anda por cima dele.
        private void MoveLens()
        {
            const float r = ToolDemoArt.LensRadius;
            var at = ToolDemoArt.Lens(_t);
            _lens.style.translate = new Translate(at.x - r, at.y - r);
            _inside.style.translate = new Translate(r - at.x * ToolDemoArt.LensZoom, r - at.y * ToolDemoArt.LensZoom);
            _rim.style.translate = new Translate(at.x - RimBox / 2, at.y - RimBox / 2);
        }

        private void Say(string[] captions)
        {
            _box.Clear();
            foreach (var caption in captions)
            {
                var cell = new VisualElement { pickingMode = PickingMode.Ignore };
                cell.AddToClassList("gw-demo__celula");
                var label = new Label(caption) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("gw-demo__legenda");
                cell.Add(label);
                _box.Add(cell);
            }
        }

        private void Fit()
        {
            var size = _frame.contentRect.size;
            if (size.x > 0 && size.y > 0)
                _stage.style.scale = new Scale(new Vector3(size.x / ToolDemoArt.Width, size.y / ToolDemoArt.Height, 1));
        }

        private static VisualElement Layer(float width, float height)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            e.style.left = 0;
            e.style.top = 0;
            e.style.width = width;
            e.style.height = height;
            return e;
        }

        private static void Display(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
