using System.Collections.Generic;
using Glasswright.Core.House;
using Glasswright.UI.Paper;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C12 · a camada por cima da planta e da tinta que se mexe: a estação com o trilho, o cais com o barco, os postais dos
    /// clientes de fora e a Ada ao lado da casa onde está (HTML: NV.mapaOv, NV.mapaOvDraw e GWada, num canvas 1000 × 614).
    /// </summary>
    public sealed class MapOverlayView : MonoBehaviour
    {
        private const float Width = (float)LivingMapPlan.Width, Height = (float)LivingMapPlan.Height;

        private static readonly Color Ink = new Color32(0x4a, 0x44, 0x3a, 0xff);
        private static readonly Color Outline = new Color32(0x2a, 0x1c, 0x0e, 0xff);

        // HTML: ST, CA e slots.
        private static readonly Vector2 Station = At(.68, .06), Quay = At(-.12, .31);
        private static readonly Vector2[] Slots = { At(-.02, -.405), At(.27, -.415), At(.55, -.405) };

        [SerializeField] private UIDocument _document;

        [Tooltip("A folha transparente que recebe o desenho.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("Pixels da textura por pixel do desenho.")]
        [SerializeField] private float _pixelRatio = 1.5f;

        [Tooltip("Os textos fixos: a estação e o cais.")]
        [SerializeField] private MapLabelText[] _labels = new MapLabelText[0];

        private readonly List<MapPostcard> _postcards = new List<MapPostcard>();
        private PaperTexture _paper;
        private VisualElement _root, _drawing;

        /// <summary>O lugar onde a Ada está desenhada.</summary>
        public string AdaAt { get; private set; } = TownMap.Home;

        public RenderTexture Texture => _paper?.Texture;

        /// <summary>O texto de um rótulo, ou null se ele está escondido (para os testes).</summary>
        internal string LabelText(string name)
        {
            var label = _root?.Q<Label>(name);
            return label == null || label.parent.style.display == DisplayStyle.None ? null : label.text;
        }

        private void Awake()
        {
            if (_document.panelSettings == null) return;
            _paper = new PaperTexture(_document, _sheet, (int)Width, (int)Height, _pixelRatio, "MapOverlay");
        }

        private void OnEnable()
        {
            _root = _document.rootVisualElement;
            _drawing = _root.Q("camada-desenho");
            _drawing.generateVisualContent += Draw;
            foreach (var l in _labels) _root.Q<Label>(l.Label).text = l.Text.GetLocalizedString();
            Show(TownMap.Home, _postcards, null);
        }

        private void OnDestroy() => _paper?.Release();

        /// <summary>Põe a Ada em <paramref name="adaAt"/> e os postais com o nome da cidade de cada um.</summary>
        public void Show(string adaAt, IReadOnlyList<MapPostcard> postcards, System.Func<MapPostcard, string> town)
        {
            AdaAt = adaAt;
            for (var i = 0; i < TownMap.PostcardSlots; i++) _root.Q("postal-" + i).style.display = DisplayStyle.None;
            if (!ReferenceEquals(postcards, _postcards))
            {
                _postcards.Clear();
                _postcards.AddRange(postcards);
            }
            foreach (var card in _postcards)
            {
                _root.Q("postal-" + card.Slot).style.display = DisplayStyle.Flex;
                if (town != null) _root.Q<Label>("postal-cidade-" + card.Slot).text = town(card);
            }
            _drawing.MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var b = new CanvasBrush(context);
            DrawStation(b, context.painter2D);
            DrawQuay(b);
            foreach (var card in _postcards) DrawRoute(b, card);
            var home = LivingMapPlan.Pin(AdaAt);
            DrawAda(b, (float)home.x - 22, (float)home.y + 34);
        }

        private static void DrawStation(CanvasBrush b, Painter2D painter)
        {
            foreach (var d in new[] { 12f, 20f })
            {
                b.Begin();
                b.Move(Station.x - 6, Station.y + d);
                b.Line(Width - 20, Station.y + d);
                b.Stroke(Ink, 2);
            }
            for (var x = Station.x + 6; x < Width - 24; x += 12) Block(b, x, Station.y + 8, 2, 16, Ink);
            MapKeyHouseArt.Draw(painter, "est", Station + new Vector2(-56, 16), .84f);
        }

        private static void DrawQuay(CanvasBrush b)
        {
            b.Rect(Quay.x - 26, Quay.y - 6, 52, 12);
            b.Fill(new Color32(0xb9, 0xad, 0x92, 0xff));
            b.Stroke(Ink, 1.5f);
            for (var k = 0; k < 5; k++) Block(b, Quay.x - 22 + k * 11, Quay.y + 6, 3, 16, Ink);
            b.Polygon(Quay + new Vector2(-18, 30), Quay + new Vector2(18, 30), Quay + new Vector2(10, 40), Quay + new Vector2(-12, 40));
            b.Fill(Ink);
        }

        // A linha pontilhada da estação ou do cais até o postal (HTML: quadraticCurveTo com setLineDash([3, 7])).
        private static void DrawRoute(CanvasBrush b, MapPostcard card)
        {
            var from = card.BySea ? Quay : Station;
            var slot = Slots[card.Slot];
            var bend = (from + slot) / 2 + new Vector2(card.BySea ? -90 : 90, 0);
            var to = slot + new Vector2(0, 18);
            b.Begin();
            b.Dashes(from, from + (bend - from) * 2 / 3, to + (bend - to) * 2 / 3, to, 3, 7, 0, 1200);
            b.Stroke(new Color32(0x5a, 0x2a, 0x1a, 0xff), 3, true); // a ponta redonda fica no canvas desde a rota da carroça (lineCap)
        }

        // HTML: GWada, com (x, y) nos pés.
        private static void DrawAda(CanvasBrush b, float x, float y)
        {
            var saved = b.Push(x, y, 0, 1.35f);
            b.Ellipse(0, 3, 11, 4);
            b.Fill(new Color(0, 0, 0, .28f));
            b.Polygon(new Vector2(-8, 0), new Vector2(-5, -18), new Vector2(5, -18), new Vector2(8, 0));
            b.Fill(new Color32(0x35, 0x50, 0x7c, 0xff));
            b.Stroke(Outline, 2);
            b.Circle(0, -25, 7.5f);
            b.Fill(new Color32(0xf1, 0xd3, 0xb1, 0xff));
            b.Stroke(Outline, 2);
            b.Begin();
            b.Move(-7, -30);
            b.Cubic(-7, -40, 7, -40, 7, -30);
            b.Fill(new Color32(0x8c, 0x5a, 0x3a, 0xff));
            b.Stroke(Outline, 2);
            b.Begin();
            b.Move(-11, -29);
            b.Line(11, -29);
            b.Stroke(Outline, 2);
            b.Pop(saved);
        }

        private static Vector2 At(double x, double z)
        {
            double2 at = LivingMapPlan.At(x, z);
            return new Vector2((float)at.x, (float)at.y);
        }

        private static void Block(CanvasBrush b, float x, float y, float w, float h, Color color)
        {
            b.Rect(x, y, w, h);
            b.Fill(color);
        }
    }
}
