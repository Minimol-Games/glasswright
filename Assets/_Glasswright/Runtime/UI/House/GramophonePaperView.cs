using Glasswright.Core.House;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C17 · os papéis do gramofone: a capa de cada disco (ou a divisória vaga, a caminho ou fora da demo), a revista do
    /// catálogo, os números do gabinete e a placa do cavalete, num painel de UI Toolkit só; cada folha 3D mostra a parte
    /// dela. HTML: aw, GWenvExtra, GWL8env e as texturas do SV.build.
    /// </summary>
    public sealed class GramophonePaperView : MonoBehaviour
    {
        internal const int SleeveSize = 256;
        private const int Columns = 5;
        private const int CanvasWidth = 1536;
        private const int CanvasHeight = 896;

        // HTML: a largura máxima do título e os tamanhos da fonte (38 a 24, aqui 44 a 28).
        private const float TitleWidth = 226;
        private const float TitleSize = 44;
        private const float SmallestTitle = 28;

        // A placa de latão: "ON THE TURNTABLE" não cabe nos 50 px do HTML.
        private const float PlateWidth = 470;
        private const float PlateSize = 56;
        private const float SmallestPlate = 36;

        private static readonly Color Ink = new Color32(74, 71, 66, 255);
        private static readonly Color BorderInk = new Color(60 / 255f, 54 / 255f, 46 / 255f, 0.55f);
        private static readonly Color DashInk = new Color32(122, 98, 67, 255);
        private static readonly Color Vinyl = new Color32(20, 19, 18, 255);
        private static readonly Color VacantPaper = new Color32(226, 209, 168, 255);
        private static readonly Color ComingPaper = new Color32(234, 217, 176, 255);
        private static readonly Color BareWood = new Color32(184, 138, 82, 255);
        private static readonly Color WoodGrain = new Color(60 / 255f, 36 / 255f, 14 / 255f, 0.14f);

        // HTML: n % 3.
        private static readonly Color[] Papers =
            { new Color32(183, 174, 157, 255), new Color32(194, 185, 168, 255), new Color32(172, 163, 146, 255) };

        [SerializeField] private UIDocument _document;

        [Tooltip("As capas, na ordem do catálogo: a da casa e as N.º 1 a 12.")]
        [SerializeField] private Renderer[] _sleeves = new Renderer[0];

        [Tooltip("A cor do rótulo de cada disco, na mesma ordem (HTML: la[n][1]).")]
        [SerializeField] private Color[] _labels = new Color[0];

        [Tooltip("O desenho do rótulo: 0 anel, 1 barras, 2 losango, 3 triângulo, 4 arcos, 5 envelope (HTML: la[n][2]).")]
        [SerializeField] private int[] _motifs = new int[0];

        [Tooltip("A capa no cavalete, igual à do disco do prato.")]
        [SerializeField] private Renderer _easelCover;

        [SerializeField] private Renderer _easelPlate;

        [SerializeField] private Renderer _catalogue;

        [Tooltip("Os trilhos do gabinete: em cima (N.º 1 a 6) e embaixo (7 a 12).")]
        [SerializeField] private Renderer[] _rails = new Renderer[0];

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 1.5f;

        private VisualElement[] _cells;
        private RecordSlotKind[] _kinds;
        private PaperTexture _paperTexture;

        public Color LabelColor(int index) => _labels[index];

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            _cells = new VisualElement[_sleeves.Length];
            _kinds = new RecordSlotKind[_sleeves.Length];
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, null, CanvasWidth, CanvasHeight, _pixelRatio, "GramophonePaper");
            for (var n = 0; n < _sleeves.Length; n++) Crop(_sleeves[n], SleeveRect(n));
            Crop(_catalogue, new Rect(1280, 0, 256, 352));
            for (var r = 0; r < _rails.Length; r++) Crop(_rails[r], new Rect(0, 768 + r * 64, 1024, 64));
            Crop(_easelPlate, new Rect(1024, 768, 512, 80));
        }

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            for (var n = 0; n < _cells.Length; n++)
            {
                var cell = _cells[n] = root.Q("disco-" + n)?.Q("capa");
                if (cell == null) continue;
                var index = n;
                cell.Q("capa-desenho").generateVisualContent += ctx => Draw(ctx.painter2D, index);
                var title = cell.Q<Label>("capa-titulo");
                title.RegisterCallback<GeometryChangedEvent>(_ => FitTitle(title));
            }
            if (root.Q<Label>("cavalete-placa") is { } plate) plate.RegisterCallback<GeometryChangedEvent>(_ => FitPlate(plate));
        }

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>A capa de um disco da oficina.</summary>
        /// <param name="corner">"N.º 1" ou "da casa".</param>
        public void ShowOwned(int index, string corner, string title) =>
            Fill(index, RecordSlotKind.Owned, null, corner, null, SleeveTitle.Balanced(title), null);

        /// <summary>O lugar de um disco pedido, que ainda não chegou.</summary>
        public void ShowOnTheWay(int index, string state, string title, string date) =>
            Fill(index, RecordSlotKind.OnTheWay, "gw-capa--a-caminho", null, state, SleeveTitle.Halved(title), date);

        /// <summary>O lugar de um disco que o catálogo vende e a oficina não tem.</summary>
        public void ShowVacant(int index, string number, string state) =>
            Fill(index, RecordSlotKind.Vacant, "gw-capa--vaga", number, state, null, null);

        /// <summary>A divisória de madeira de um disco que não está na demo.</summary>
        public void ShowNotInDemo(int index, string number) =>
            Fill(index, RecordSlotKind.NotInDemo, "gw-capa--fora", number, null, null, null);

        /// <summary>A capa e a placa do cavalete: "TOCANDO AGORA" ou "NO PRATO".</summary>
        public void ShowEasel(int index, string plate)
        {
            Crop(_easelCover, SleeveRect(index));
            if (_document.rootVisualElement?.Q<Label>("cavalete-placa") is not { } label) return;
            label.text = plate;
            FitPlate(label);
        }

        /// <summary>A linha "Catálogo de" da revista.</summary>
        public void ShowCatalogue(string brand, string line, string season)
        {
            var root = _document.rootVisualElement;
            if (root == null) return;
            root.Q<Label>("catalogo-marca").text = brand;
            root.Q<Label>("catalogo-de").text = line;
            root.Q<Label>("catalogo-estacao").text = season;
        }

        /// <summary>Os textos de uma capa, separados por "|" (testes).</summary>
        internal string TextOf(int index)
        {
            var c = _cells[index];
            var parts = new[] { "capa-numero", "capa-estado", "capa-titulo", "capa-data" };
            return string.Join("|", System.Array.FindAll(System.Array.ConvertAll(parts, p => c.Q<Label>(p).text), t => !string.IsNullOrEmpty(t)));
        }

        internal string PlateText => _document.rootVisualElement.Q<Label>("cavalete-placa").text;

        private void Fill(int index, RecordSlotKind kind, string variant, string number, string state, string title, string date)
        {
            _kinds[index] = kind;
            var c = _cells[index];
            if (c == null) return;
            c.ClearClassList();
            c.AddToClassList("gw-capa");
            if (variant != null) c.AddToClassList(variant);
            c.Q<Label>("capa-numero").text = number ?? "";
            c.Q<Label>("capa-estado").text = state ?? "";
            c.Q<Label>("capa-data").text = date ?? "";
            var label = c.Q<Label>("capa-titulo");
            label.text = title ?? "";
            FitTitle(label);
            c.Q("capa-desenho").MarkDirtyRepaint();
        }

        // HTML: while (fz > 24 && a linha mais larga passa de 226) fz−−. A largura cresce com o tamanho, então basta dividir.
        private static void FitTitle(Label title) => Fit(title, TitleWidth, SmallestTitle, TitleSize);

        private static void FitPlate(Label plate) => Fit(plate, PlateWidth, SmallestPlate, PlateSize);

        private static void Fit(Label label, float room, float smallest, float largest)
        {
            var size = label.resolvedStyle.fontSize;
            if (label.panel == null || size <= 0 || string.IsNullOrEmpty(label.text)) return;
            var width = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
            if (width <= 0) return;
            label.style.fontSize = math.clamp(math.floor(size * room / width), smallest, largest);
        }

        private static Rect SleeveRect(int index) =>
            new Rect(index % Columns * SleeveSize, index / Columns * SleeveSize, SleeveSize, SleeveSize);

        // A parte da textura que a folha mostra; o y da textura sobe e o do painel desce.
        private void Crop(Renderer sheet, Rect area)
        {
            if (sheet == null || _paperTexture == null) return;
            var block = new MaterialPropertyBlock();
            sheet.GetPropertyBlock(block);
            block.SetTexture("_BaseMap", _paperTexture.Texture);
            block.SetVector("_BaseMap_ST", new Vector4(area.width / CanvasWidth, area.height / CanvasHeight,
                area.x / CanvasWidth, 1 - area.yMax / CanvasHeight));
            sheet.SetPropertyBlock(block);
        }

        private void Draw(Painter2D p, int index)
        {
            switch (_kinds[index])
            {
                case RecordSlotKind.NotInDemo:
                    Box(p, BareWood, 0, 0, SleeveSize, SleeveSize);
                    for (var q = 0; q < 24; q++) Box(p, WoodGrain, 0, 4 + q * 10.6f, SleeveSize, 2);
                    return;
                case RecordSlotKind.Vacant:
                case RecordSlotKind.OnTheWay:
                    Box(p, _kinds[index] == RecordSlotKind.OnTheWay ? ComingPaper : VacantPaper, 0, 0, SleeveSize, SleeveSize);
                    Dashes(p);
                    return;
            }
            Box(p, Papers[index % Papers.Length], 0, 0, SleeveSize, SleeveSize);
            Frame(p, 9, 3);
            Frame(p, 15, 1);
            // HTML: translate(128, 88) scale(0,8) translate(−128, −128).
            Disc(p, Vinyl, 58);
            Disc(p, _labels[index], 46);
            Motif(p, _motifs[index], _labels[index]);
        }

        private static Vector2 At(float x, float y) => new Vector2(128 + (x - 128) * 0.8f, 88 + (y - 128) * 0.8f);

        private static void Motif(Painter2D p, int motif, Color label)
        {
            p.strokeColor = p.fillColor = Ink;
            p.lineWidth = 4;
            switch (motif)
            {
                case 0:
                    p.BeginPath();
                    p.Arc(At(128, 128), 22 * 0.8f, 0, 360);
                    p.Stroke();
                    break;
                case 1:
                    for (var s = 0; s < 4; s++) Shape(p, true, At(104 + s * 14, 108 + s % 2 * 10), At(110 + s * 14, 108 + s % 2 * 10), At(110 + s * 14, 142 + s % 2 * 10), At(104 + s * 14, 142 + s % 2 * 10));
                    break;
                case 2:
                    Shape(p, true, At(128, 100), At(156, 128), At(128, 156), At(100, 128));
                    break;
                case 3:
                    Shape(p, false, At(128, 102), At(154, 150), At(102, 150));
                    break;
                case 4:
                    for (var s = 0; s < 3; s++)
                    {
                        p.BeginPath();
                        p.Arc(At(128, 150 - s * 14), 24 * 0.8f, 180 * 1.15f, 180 * 1.85f);
                        p.Stroke();
                    }
                    break;
                case 5:
                    Shape(p, true, At(106, 112), At(150, 112), At(150, 142), At(106, 142));
                    p.fillColor = label;
                    Shape(p, true, At(106, 112), At(128, 130), At(150, 112));
                    Shape(p, false, At(106, 112), At(128, 130), At(150, 112));
                    break;
            }
        }

        private static void Shape(Painter2D p, bool fill, params Vector2[] points)
        {
            p.BeginPath();
            p.MoveTo(points[0]);
            for (var i = 1; i < points.Length; i++) p.LineTo(points[i]);
            p.ClosePath();
            if (fill) p.Fill();
            else p.Stroke();
        }

        private static void Disc(Painter2D p, Color color, float radius)
        {
            p.fillColor = color;
            p.BeginPath();
            p.Arc(At(128, 128), radius * 0.8f, 0, 360);
            p.Fill();
        }

        private static void Box(Painter2D p, Color color, float x, float y, float w, float h)
        {
            p.fillColor = color;
            Shape(p, true, new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h));
        }

        private static void Frame(Painter2D p, float inset, float width)
        {
            p.strokeColor = BorderInk;
            p.lineWidth = width;
            var far = SleeveSize - inset;
            Shape(p, false, new Vector2(inset, inset), new Vector2(far, inset), new Vector2(far, far), new Vector2(inset, far));
        }

        // HTML: strokeRect(12, 12, 232, 232) com setLineDash([10, 8]); o ritmo atravessa os cantos.
        private static void Dashes(Painter2D p)
        {
            const float side = 232, on = 10, off = 8;
            p.strokeColor = DashInk;
            p.lineWidth = 5;
            p.BeginPath();
            for (var t = 0f; t < side * 4; t += on + off)
            {
                var end = Mathf.Min(t + on, side * 4);
                var corner = (Mathf.Floor(t / side) + 1) * side;
                p.MoveTo(OnFrame(t, side));
                if (end > corner) p.LineTo(OnFrame(corner, side));
                p.LineTo(OnFrame(end, side));
            }
            p.Stroke();
        }

        private static Vector2 OnFrame(float t, float side)
        {
            var edge = (int)(t / side) % 4;
            var along = t - Mathf.Floor(t / side) * side;
            var o = new Vector2(12, 12);
            return edge switch
            {
                0 => o + new Vector2(along, 0),
                1 => o + new Vector2(side, along),
                2 => o + new Vector2(side - along, side),
                _ => o + new Vector2(0, side - along),
            };
        }
    }
}
