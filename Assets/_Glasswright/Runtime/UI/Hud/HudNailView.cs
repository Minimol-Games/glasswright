using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Hud
{
    /// <summary>
    /// E10 · o prego com etiquetas embaixo da lata: o que já foi pago e ainda não está na mão, verde quando chegou. Só
    /// mostra; não recebe clique. HTML: #gwL8Prego.
    /// </summary>
    public sealed class HudNailView : MonoBehaviour
    {
        private const string OnClass = "gw-nail--on";
        private const string ArrivedClass = "gw-nail__tag--ok";

        private static readonly Color Paper = new Color(233 / 255f, 215 / 255f, 166 / 255f);
        private static readonly Color Arrived = new Color(207 / 255f, 224 / 255f, 196 / 255f);
        private static readonly Color Brass = new Color(138 / 255f, 100 / 255f, 32 / 255f);
        private static readonly Color Shine = new Color(1f, 233 / 255f, 176 / 255f);

        [SerializeField] private UIDocument _document;

        private VisualElement _root;
        private Label[] _tags = new Label[0];

        internal bool Shown => _root != null && _root.ClassListContains(OnClass);

        internal int Count { get; private set; }

        internal string TagText(int i) => _tags[i].text;

        internal bool TagArrived(int i) => _tags[i].parent.ClassListContains(ArrivedClass);

        private void OnEnable()
        {
            var doc = _document != null ? _document.rootVisualElement : null;
            _root = doc?.Q("nail");
            if (_root == null) return;
            _root.Q("nail-head").generateVisualContent += DrawHead;
            _tags = _root.Query<Label>(className: "gw-nail__text").ToList().ToArray();
            foreach (var tag in _tags) tag.parent.generateVisualContent += DrawTag;
        }

        /// <summary>Escreve as etiquetas; as que sobram somem.</summary>
        public void Write(string[] texts, bool[] arrived)
        {
            if (_root == null) OnEnable();
            Count = Mathf.Min(texts.Length, _tags.Length);
            for (var i = 0; i < _tags.Length; i++)
            {
                var tag = _tags[i].parent;
                tag.style.display = i < Count ? DisplayStyle.Flex : DisplayStyle.None;
                if (i >= Count) continue;
                _tags[i].text = texts[i];
                tag.EnableInClassList(ArrivedClass, arrived[i]);
                tag.MarkDirtyRepaint();
            }
        }

        /// <summary>Mostra o prego quando há etiqueta.</summary>
        public void SetShown(bool on) => _root?.EnableInClassList(OnClass, on && Count > 0);

        // HTML: clip-path polygon(.7em 0, 100% 0, 100% 100%, .7em 100%, 0 50%), a ponta para a esquerda.
        private static void DrawTag(MeshGenerationContext ctx)
        {
            var box = ctx.visualElement.layout.size;
            if (box.x <= 0 || box.y <= 0) return;
            const float point = 12;
            var p = ctx.painter2D;
            p.fillColor = ctx.visualElement.ClassListContains(ArrivedClass) ? Arrived : Paper;
            p.BeginPath();
            p.MoveTo(new Vector2(point, 0));
            p.LineTo(new Vector2(box.x, 0));
            p.LineTo(box);
            p.LineTo(new Vector2(point, box.y));
            p.LineTo(new Vector2(0, box.y / 2));
            p.ClosePath();
            p.Fill();
        }

        private static void DrawHead(MeshGenerationContext ctx)
        {
            var r = ctx.visualElement.layout.width / 2;
            if (r <= 0) return;
            var p = ctx.painter2D;
            p.fillColor = Brass;
            p.BeginPath();
            p.Arc(new Vector2(r, r), r, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
            p.fillColor = Shine;
            p.BeginPath();
            p.Arc(new Vector2(r * 0.7f, r * 0.7f), r * 0.4f, Angle.Degrees(0), Angle.Degrees(360));
            p.Fill();
        }
    }
}
