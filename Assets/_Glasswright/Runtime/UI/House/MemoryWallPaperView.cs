using Glasswright.Core.House;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.House
{
    /// <summary>
    /// C16 · as fotos, as cartas e as vagas tracejadas da parede de memórias: um painel de UI Toolkit com seis vagas de
    /// 520 × 420 numa textura só, e cada folha 3D mostra a parte dela. HTML: memPhoto, memLetter e GWdashDraw.
    /// </summary>
    public sealed class MemoryWallPaperView : MonoBehaviour
    {
        // HTML: ft(520, 420) por vaga e ft(300, 250) no tracejado, que aqui usa o canto de cima da mesma vaga.
        internal const int SlotWidth = 520;
        internal const int SlotHeight = 420;
        internal const int EmptyWidth = 300;
        internal const int EmptyHeight = 250;
        private const int Columns = 3;
        private const int Rows = 2;
        private const int CanvasWidth = SlotWidth * Columns;
        private const int CanvasHeight = SlotHeight * Rows;

        // HTML: memPhoto, a cena de r = 23 a a = 313 de altura.
        private const float SceneTop = 23;
        private const float SceneHeight = 313;

        // HTML: strokeRect(8, 8, W − 16, H − 16) com 5 px e setLineDash([16, 12]).
        private static readonly Color DashInk = new Color(40 / 255f, 36 / 255f, 30 / 255f, 0.6f);
        private const float DashOn = 16;
        private const float DashOff = 12;

        [SerializeField] private UIDocument _document;

        [Tooltip("As folhas de papel de cada vaga (foto ou carta), na ordem das vagas.")]
        [SerializeField] private Renderer[] _papers = new Renderer[0];

        [Tooltip("As vagas tracejadas, na mesma ordem.")]
        [SerializeField] private Renderer[] _empties = new Renderer[0];

        [Tooltip("Pixels da textura por pixel do canvas do HTML.")]
        [SerializeField, Range(1f, 3f)] private float _pixelRatio = 1.5f;

        private readonly VisualElement[] _slots = new VisualElement[MemoryWall.SlotCount];
        private readonly string[] _kinds = new string[MemoryWall.SlotCount];
        private PaperTexture _paperTexture;

        /// <summary>A textura com as seis vagas.</summary>
        public RenderTexture Texture => _paperTexture?.Texture;

        private void Awake()
        {
            if (_document == null) _document = GetComponent<UIDocument>();
            if (_document.panelSettings == null) return;
            _paperTexture = new PaperTexture(_document, null, CanvasWidth, CanvasHeight, _pixelRatio, "MemoryWallPaper");
            for (var k = 0; k < MemoryWall.SlotCount; k++)
            {
                Crop(_papers[k], k, SlotWidth, SlotHeight);
                Crop(_empties[k], k, EmptyWidth, EmptyHeight);
            }
        }

        private void OnEnable()
        {
            var root = _document.rootVisualElement;
            for (var k = 0; k < MemoryWall.SlotCount; k++)
            {
                _slots[k] = root.Q("vaga-" + k)?.Q("memoria");
                _kinds[k] = null;
                if (_slots[k]?.Q("memoria-vaga") is { } empty) empty.generateVisualContent += DrawDashes;
            }
        }

        private void OnDestroy() => _paperTexture?.Release();

        /// <summary>A foto sépia de uma janela entregue na cidade. HTML: memPhoto.</summary>
        /// <param name="slot">A vaga.</param>
        /// <param name="room">O cômodo do cliente (cozinha, sala ou capela): a parede e quem aparece na foto.</param>
        /// <param name="art">A arte do vitral já em sépia.</param>
        /// <param name="caption">"Padaria da Lucy · abril de 1907".</param>
        public void ShowPhoto(int slot, string room, Texture art, string caption)
        {
            var s = Begin(slot, "foto", room);
            if (s == null) return;
            s.Q<Label>("memoria-legenda").text = caption ?? "";
            var image = s.Q("memoria-arte");
            var sill = s.Q("memoria-peitoril");
            if (art == null) return;
            // HTML: k = min(0,36·W / largura, 0,5·a / altura); o centro em 0,42·W e o pé em r + 0,62·a.
            var k = Mathf.Min(SlotWidth * 0.36f / art.width, SceneHeight * 0.5f / art.height);
            var size = new Vector2(art.width, art.height) * k;
            var left = SlotWidth * 0.42f - size.x / 2;
            var foot = SceneTop + SceneHeight * 0.62f;
            image.style.backgroundImage = art is RenderTexture rt ? Background.FromRenderTexture(rt) : new StyleBackground((Texture2D)art);
            Place(image, left, foot - size.y, size.x);
            image.style.height = size.y;
            Place(sill, left - 6, foot, size.x + 12);
        }

        /// <summary>A carta de agradecimento de uma encomenda de fora. HTML: memLetter.</summary>
        public void ShowLetter(int slot, string city, string body, string signature, ThanksPaper paper)
        {
            var s = Begin(slot, "carta", paper == ThanksPaper.Ruled ? "pautado" : paper == ThanksPaper.SeaMist ? "maresia" : null);
            if (s == null) return;
            city ??= "";
            s.Q<Label>("memoria-cidade").text = city + ",";
            s.Q<Label>("memoria-corpo").text = body ?? "";
            s.Q<Label>("memoria-assinatura").text = "\u2014 " + signature;
            var mark = city.ToUpperInvariant();
            s.Q<Label>("memoria-carimbo-cidade").text = mark.Length > 11 ? mark.Substring(0, 11) : mark;
        }

        /// <summary>A vaga tracejada, com o lugar quando a carta da encomenda já chegou. HTML: GWdashDraw.</summary>
        public void ShowEmpty(int slot, string label)
        {
            var s = Begin(slot, "vaga", null);
            if (s != null) s.Q<Label>("memoria-vaga-rotulo").text = label ?? "";
        }

        /// <summary>Os textos de uma vaga (testes), separados por "|".</summary>
        internal string TextOf(int slot)
        {
            var s = _slots[slot];
            return s == null ? "" : _kinds[slot] switch
            {
                "foto" => s.Q<Label>("memoria-legenda").text,
                "carta" => s.Q<Label>("memoria-cidade").text + "|" + s.Q<Label>("memoria-corpo").text + "|" + s.Q<Label>("memoria-assinatura").text,
                "vaga" => s.Q<Label>("memoria-vaga-rotulo").text,
                _ => "",
            };
        }

        private VisualElement Begin(int slot, string kind, string variant)
        {
            _papers[slot].gameObject.SetActive(kind != "vaga");
            _empties[slot].gameObject.SetActive(kind == "vaga");
            var s = _slots[slot];
            if (s == null) return null;
            _kinds[slot] = kind;
            s.ClearClassList();
            s.AddToClassList("gw-memoria");
            s.AddToClassList("gw-memoria--" + kind);
            if (variant != null) s.AddToClassList("gw-memoria--" + variant);
            return s;
        }

        private static void Place(VisualElement e, float left, float top, float width)
        {
            e.style.left = left;
            e.style.top = top;
            e.style.width = width;
        }

        // A parte da textura que a folha mostra; o y da textura sobe e o do painel desce.
        private void Crop(Renderer sheet, int slot, int width, int height)
        {
            if (sheet == null) return;
            var x = slot % Columns * SlotWidth;
            var y = slot / Columns * SlotHeight;
            var block = new MaterialPropertyBlock();
            sheet.GetPropertyBlock(block);
            block.SetTexture("_BaseMap", Texture);
            block.SetVector("_BaseMap_ST", new Vector4((float)width / CanvasWidth, (float)height / CanvasHeight,
                (float)x / CanvasWidth, 1 - (float)(y + height) / CanvasHeight));
            sheet.SetPropertyBlock(block);
        }

        private static void DrawDashes(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.strokeColor = DashInk;
            p.lineWidth = 5;
            p.BeginPath();
            var corners = new[]
            {
                new Vector2(8, 8), new Vector2(EmptyWidth - 8, 8), new Vector2(EmptyWidth - 8, EmptyHeight - 8),
                new Vector2(8, EmptyHeight - 8), new Vector2(8, 8),
            };
            var start = 0f; // onde o traço seguinte começa no lado; o ritmo atravessa os cantos
            for (var i = 0; i < 4; i++)
            {
                var length = Vector2.Distance(corners[i], corners[i + 1]);
                var dir = (corners[i + 1] - corners[i]) / length;
                var t = start;
                for (; t < length; t += DashOn + DashOff)
                {
                    if (t + DashOn <= 0) continue;
                    p.MoveTo(corners[i] + dir * Mathf.Max(0, t));
                    p.LineTo(corners[i] + dir * Mathf.Min(length, t + DashOn));
                }
                start = t - length - (DashOn + DashOff);
                if (start + DashOn <= 0) start += DashOn + DashOff;
            }
            p.Stroke();
        }
    }
}
