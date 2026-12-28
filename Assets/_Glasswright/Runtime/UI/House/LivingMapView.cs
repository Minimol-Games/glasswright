using System.Collections.Generic;
using Glasswright.Core.House;
using Glasswright.UI.Paper;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C12 · a tinta que se mexe sobre a planta de Merrowby, redesenhada 10 vezes por segundo (HTML: GWmv, desenha e tick):
    /// nuvens, maré, barco, fumaça, janelas, gaivotas, pessoas, carroça, trem, sino e a pena que cai. Com movimento
    /// reduzido, um desenho só, parado.
    /// </summary>
    public sealed class LivingMapView : MonoBehaviour
    {
        private const float Width = (float)LivingMapPlan.Width, Height = (float)LivingMapPlan.Height;

        // HTML: a vida "prende a respiração" com a etiqueta aberta (alvo 0,25, constante de 0,05 s).
        private const float HeldOpacity = .25f, HoldSeconds = .05f;

        private static readonly int Opacity = Shader.PropertyToID("_Opacity");
        private static readonly Color Paper = new Color32(0xEC, 0xDC, 0xB6, 0xFF);
        private static readonly Color Lamp = new Color32(255, 206, 70, 255);

        [SerializeField] private UIDocument _document;

        [Tooltip("A folha transparente por cima do mapa que recebe a tinta.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do desenho (HTML: 750 / 1000).")]
        [SerializeField] private float _pixelRatio = 1f;

        [Tooltip("Segundos entre um desenho e o outro (HTML: 0,1).")]
        [SerializeField] private float _redrawEvery = .1f;

        private readonly List<double2> _pins = new List<double2>();
        private readonly List<double2> _windows = new List<double2>();
        private PaperTexture _paper;
        private VisualElement _drawing;
        private MaterialPropertyBlock _block;
        private LivingMapTown _town;
        private double2 _home;
        private double2? _bakery;
        private int _day;
        private bool _still;
        private float _sinceDraw, _opacity = 1;

        /// <summary>O tempo e o que o jogador mexeu; null antes de a tela abrir.</summary>
        public LivingMap Life { get; private set; }

        public RenderTexture Texture => _paper?.Texture;

        /// <summary>Quantas vezes foi redesenhado (para os testes).</summary>
        internal int Drawings { get; private set; }

        private void Awake()
        {
            if (_document.panelSettings == null) return;
            _paper = new PaperTexture(_document, _sheet, (int)Width, (int)Height, _pixelRatio, "LivingMap");
        }

        private void OnEnable()
        {
            _drawing = new VisualElement { pickingMode = PickingMode.Ignore };
            _drawing.style.position = Position.Absolute;
            _drawing.style.width = Width;
            _drawing.style.height = Height;
            _drawing.generateVisualContent += Draw;
            _document.rootVisualElement.Add(_drawing);
        }

        private void OnDestroy() => _paper?.Release();

        /// <summary>A tela abriu, com os alfinetes à vista (HTML: M.enter).</summary>
        public void Enter(int hour, int day, IEnumerable<string> pins)
        {
            Life = new LivingMap(hour);
            _day = day;
            _pins.Clear();
            _bakery = null;
            foreach (var id in pins)
            {
                _pins.Add(LivingMapPlan.Pin(id));
                if (id == "E01") _bakery = LivingMapPlan.Pin(id);
            }
            _home = LivingMapPlan.Pin(TownMap.Home);
            LivingMapPlan.Windows(_pins, LivingMapPlan.Pin("E01"), _windows);
            _opacity = 1;
            Fade();
            Redraw();
        }

        /// <summary>Passa o tempo; <paramref name="held"/>: uma etiqueta está aberta e a tinta recua.</summary>
        public void Tick(float seconds, int hour, LivingMapTown town, bool held, bool reducedMotion)
        {
            if (Life == null) return;
            _town = town;
            var redraw = Life.Tick(seconds, hour, reducedMotion) || _still != reducedMotion;
            _still = reducedMotion;
            var opacity = reducedMotion ? 1
                : Mathf.Lerp(_opacity, held ? HeldOpacity : 1, 1 - Mathf.Exp(-seconds / HoldSeconds));
            if (!Mathf.Approximately(opacity, _opacity))
            {
                _opacity = opacity;
                Fade();
            }
            _sinceDraw += seconds;
            if (redraw || (!reducedMotion && _sinceDraw >= _redrawEvery)) Redraw();
        }

        /// <summary>O toque do ponteiro na cena: o sino e as gaivotas (HTML: M.brincar).</summary>
        public bool Touch(Ray ray)
        {
            if (Life == null || !new Plane(_sheet.transform.forward, _sheet.transform.position).Raycast(ray, out var distance)) return false;
            var at = _sheet.transform.InverseTransformPoint(ray.GetPoint(distance));
            return Life.Touch(new double2((at.x + .5) * Width, (.5 - at.y) * Height));
        }

        private void Redraw()
        {
            _sinceDraw = 0;
            Drawings++;
            _drawing?.MarkDirtyRepaint();
        }

        private void Fade()
        {
            _block ??= new MaterialPropertyBlock();
            _sheet.GetPropertyBlock(_block);
            _block.SetFloat(Opacity, _opacity);
            _sheet.SetPropertyBlock(_block);
        }

        private void Draw(MeshGenerationContext context)
        {
            if (Life == null) return;
            var b = new CanvasBrush(context);
            var t = _still ? LivingMapPlan.StillTime : Life.Time;
            var hour = Life.Hour;
            if (hour != 1)
            {
                b.Rect(0, 0, Width, Height);
                b.Fill(hour == 0 ? Tone(new Color32(255, 205, 140, 255), .05f) : Tone(new Color32(40, 50, 100, 255), .1f));
            }
            if (hour < 2 && !_still) Clouds(b, t);
            Tide(b, hour, t);
            Boat(b, t);
            var wind = LivingMapPlan.Wind(_day);
            if (_bakery is double2 bakery) Smoke(b, bakery + new double2(-42, 2), wind, t, 0);
            Smoke(b, _home + new double2(-42, -4), wind, t, 1.3);

            // Os viventes aparecem aos poucos, a partir de 1 s.
            b.Alpha = _still ? 1 : Mathf.Clamp01((float)(t - 1) / 1.5f);
            if (b.Alpha <= 0) return;
            if (hour == 2) Windows(b, t);
            else Gulls(b, t);
            People(b, hour, t);
            Cart(b, t);
            if (_town.MailComing) Train(b, wind, t);
            Bell(b, t);
            Feather(b, t);
        }

        private static void Clouds(CanvasBrush b, double t)
        {
            for (var k = 0; k < 2; k++)
                b.Glow((float)((t * 5 + 420 * k) % 1500) - 250, 170 + k * 200, 150, Tone(new Color32(70, 60, 40, 255), .07f));
        }

        // As hachuras do estuário, no contorno da margem da planta (MapPaperView.CanalPath), tracejadas.
        private static void Tide(CanvasBrush b, int hour, double t)
        {
            var tide = (float)LivingMapPlan.Tide(hour, t);
            for (var m = 1; m <= 4; m++)
            {
                var down = m * 13 + tide;
                Vector2 P(double x, double z) => new Vector2((float)LivingMapPlan.At(x, 0).x, (float)LivingMapPlan.At(0, z).y + down);
                Vector2 start = P(-.75, .3), middle = P(.05, .3), end = P(.75, .3);
                b.Begin();
                var walked = -(float)(t * 3) * (m % 2 == 1 ? 1 : -1);
                walked = Dashes(b, start, P(-.4, .22), P(-.2, .36), middle, walked);
                Dashes(b, middle, P(.3, .25), P(.5, .36), end, walked);
                b.Stroke(Ink(.38f - m * .05f), 1.5f);
            }
        }

        // HTML: setLineDash([14, 18]) com lineDashOffset; o Painter2D não traceja. Devolve onde o tracejado parou.
        private static float Dashes(CanvasBrush b, Vector2 a, Vector2 c1, Vector2 c2, Vector2 z, float walked)
        {
            const int steps = 160;
            const float on = 14, period = 32;
            var last = a;
            var drawing = false;
            for (var i = 1; i <= steps; i++)
            {
                float u = i / (float)steps, v = 1 - u;
                var next = v * v * v * a + 3 * v * v * u * c1 + 3 * v * u * u * c2 + u * u * u * z;
                walked += Vector2.Distance(last, next);
                var dash = Mathf.Repeat(walked, period) < on;
                if (dash && !drawing) b.Move(last.x, last.y);
                if (dash) b.Line(next.x, next.y);
                drawing = dash;
                last = next;
            }
            return walked;
        }

        private void Boat(CanvasBrush b, double t)
        {
            float x = (float)LivingMapPlan.Boat.x, y = (float)LivingMapPlan.Boat.y;
            for (var k = 0; k < 2; k++)
            {
                var f = (float)((t * .5 + k * .5) % 1);
                b.Alpha = (1 - f) * (_still ? .6f : 1);
                b.Begin();
                for (var i = 0; i <= 28; i++)
                {
                    var a = Mathf.PI * 2 * i / 28;
                    var p = new Vector2(x + Mathf.Cos(a) * (22 + f * 12), y + Mathf.Sin(a) * (4 + f * 3));
                    if (i == 0) b.Move(p.x, p.y);
                    else b.Line(p.x, p.y);
                }
                b.Stroke(Ink(.4f), 1.2f);
            }
            b.Alpha = 1;
            b.Polygon(new Vector2(x, y - 22), new Vector2(x + 9, y - 19 + Mathf.Sin((float)t * 3) * 2), new Vector2(x, y - 16));
            b.Fill(Ink(.5f));
        }

        private void Smoke(CanvasBrush b, double2 chimney, double wind, double t, double offset, double strength = 1)
        {
            for (var k = 0; k < LivingMapPlan.Puffs; k++)
            {
                var puff = LivingMapPlan.Puff(k, chimney, wind, t, offset, strength);
                if (!Free(puff.xy)) continue;
                b.Circle((float)puff.x, (float)puff.y, (float)puff.z);
                b.Fill(Ink((float)puff.w));
            }
        }

        private void Windows(CanvasBrush b, double t)
        {
            for (var k = 0; k < _windows.Count; k++)
            {
                if (!_still && t - Life.HourChangedAt < k * 1.3 + .5) break;
                float x = (float)_windows[k].x, y = (float)_windows[k].y;
                b.Circle(x, y, 6);
                b.Fill(Tone(new Color32(255, 214, 90, 255), .16f));
                Block(b, x - 1.5f, y - 1.5f, 3, 3, Tone(Lamp, .55f));
            }
            Block(b, (float)_home.x - 33, (float)_home.y + 8, 3, 3, Tone(Lamp, .55f));
        }

        private void Gulls(CanvasBrush b, double t)
        {
            for (var i = 0; i < LivingMapPlan.Gulls; i++)
            {
                bool perched;
                var at = _still ? LivingMapPlan.Gull(i, t, out perched) : Life.Gull(i, out perched);
                if (!Free(at)) continue;
                var saved = b.Push((float)at.x, (float)at.y, 0, 1.9f);
                b.Begin();
                if (perched)
                {
                    b.Move(-5, 0);
                    b.Curve(0, -4, 5, 0);
                    b.Move(4, -1);
                    b.Line(7, -3);
                }
                else
                {
                    var wing = Mathf.Sin((float)t * 6 + i * 2) * 3.5f;
                    b.Move(-7, -wing);
                    b.Curve(-3, -4 - wing * .4f, 0, 0);
                    b.Curve(3, -4 - wing * .4f, 7, -wing);
                }
                b.Stroke(Ink(.7f), 1.6f, true);
                b.Pop(saved);
            }
        }

        // De dia andam; à noite somem uma a uma.
        private void People(CanvasBrush b, int hour, double t)
        {
            for (var i = 0; i < LivingMapPlan.People; i++)
            {
                if (hour == 2 && (_still || t - Life.HourChangedAt > 2 + i * 3)) continue;
                var at = LivingMapPlan.Person(i, t);
                if (!Free(at)) continue;
                var bob = _still ? 0 : Mathf.Abs(Mathf.Sin((float)t * 5 + i)) * 1.2f;
                float x = (float)at.x, y = (float)at.y - bob;
                b.Circle(x, y - 6, 1.8f);
                b.Fill(Ink(.5f));
                Block(b, x - 1.5f, y - 4, 3, 5, Ink(.5f));
            }
        }

        private void Cart(CanvasBrush b, double t)
        {
            if (_town.CartAtDoor) CartAt(b, _home + new double2(46, 24), true, 1);
            else if (_still)
            {
                if (_town.GlassOrdered) CartAt(b, LivingMapPlan.CartAt(.45), true, 1);
            }
            else if (LivingMapPlan.Cart(t) is double2 at) CartAt(b, at, _town.GlassOrdered, (float)LivingMapPlan.CartFade(t));
        }

        private void CartAt(CanvasBrush b, double2 at, bool loaded, float alpha)
        {
            if (!Free(at)) return;
            // HTML: globalAlpha = a, sem o aparecer dos outros.
            var before = b.Alpha;
            b.Alpha = alpha;
            var saved = b.Push((float)at.x, (float)at.y, 0, 1.8f);
            var ink = Ink(.55f);
            Block(b, -7, -7, 14, 5, ink);
            b.Circle(-4, -1.5f, 2.2f);
            b.Fill(ink);
            b.Circle(4, -1.5f, 2.2f);
            b.Fill(ink);
            if (loaded) Block(b, -4, -13, 7, 6, ink);
            Block(b, -12, -6, 5, 3, ink);
            b.Pop(saved);
            b.Alpha = before;
        }

        private void Train(CanvasBrush b, double wind, double t)
        {
            var at = _still ? LivingMapPlan.TrainStop : LivingMapPlan.Train(t);
            if (!(at is double2 q) || q.x >= 1040) return;
            float x = (float)q.x, y = (float)q.y;
            var ink = Ink(.55f);
            Block(b, x - 7, y - 2, 14, 7, ink);
            Block(b, x - 6, y - 7, 4, 5, ink);
            for (var k = 1; k < 3; k++) Block(b, x + 1 + k * 11, y, 9, 5, ink);
            Smoke(b, q + new double2(-4, -8), wind - .4, t, 2, 1.1);
        }

        private void Bell(CanvasBrush b, double t)
        {
            var since = _still || Life.BellAt == null ? double.PositiveInfinity : t - Life.BellAt.Value;
            var swing = double.IsInfinity(since) ? 0 : .5f * Mathf.Exp((float)-since * 1.2f) * Mathf.Sin((float)since * 10);
            float x = (float)LivingMapPlan.Bell.x, y = (float)LivingMapPlan.Bell.y - 5;
            var saved = b.Push(x, y, swing);
            b.Begin();
            b.Move(-5, 5);
            b.Curve(-4, -4, 0, -5);
            b.Curve(4, -4, 5, 5);
            b.Line(-5, 5);
            b.Fill(Ink(.55f));
            Block(b, -1, 5, 2, 2, Ink(.55f));
            b.Pop(saved);
            if (since >= 1.2) return;
            var f = (float)since / 1.2f;
            for (var k = 0; k < 2; k++)
            {
                b.Arc(x, y, 8 + f * 8 + k * 5, -2.4f, -.7f);
                b.Stroke(Ink(.4f * (1 - f)), 1.2f);
            }
        }

        private void Feather(CanvasBrush b, double t)
        {
            if (_still || !(Life.FeatherFrom is double2 from) || t - Life.FeatherAt >= LivingMap.FeatherSeconds) return;
            var f = (float)((t - Life.FeatherAt) / LivingMap.FeatherSeconds);
            float x = (float)from.x + Mathf.Sin(f * 9) * 6, y = (float)from.y + f * 40;
            if (!Free(new double2(x, y))) return;
            b.Begin();
            b.Move(x - 3, y);
            b.Curve(x, y - 3, x + 3, y);
            b.Stroke(Ink(.45f * (1 - f)), 1.2f);
        }

        private bool Free(double2 at) => LivingMapPlan.Free(at, _pins);

        private static void Block(CanvasBrush b, float x, float y, float w, float h, Color color)
        {
            b.Rect(x, y, w, h);
            b.Fill(color);
        }

        // HTML: INK, a sépia, nunca acima de 0,55.
        private static Color Ink(float alpha) => Tone(new Color32(98, 74, 44, 255), Mathf.Min(.55f, alpha));

        // O canvas mistura em sRGB e a tela em linear, onde o escuro sobre o papel sai mais claro: a opacidade é acertada para
        // o cinza resultante ser o mesmo.
        private static Color Tone(Color color, float alpha)
        {
            float under = Paper.grayscale, over = color.grayscale;
            if (Mathf.Abs(under - over) > .05f)
            {
                var linear = Mathf.GammaToLinearSpace(under);
                alpha = (linear - Mathf.GammaToLinearSpace(Mathf.Lerp(under, over, alpha))) / (linear - Mathf.GammaToLinearSpace(over));
            }
            color.a = alpha;
            return color;
        }
    }
}
