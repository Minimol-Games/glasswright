using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C02, C13 · o cartão 1:1 sobre a mesa de montagem, do tamanho do vitral, com os painéis prontos em cima, e as
    /// pranchas atrás da pasta da galeria. HTML: r.buildCart, r.tablePanels, r.kit e me.GWpanels.
    /// </summary>
    public sealed class WorkshopTableView : MonoBehaviour
    {
        private static readonly int BaseMapStId = Shader.PropertyToID("_BaseMap_ST");

        // HTML: a folha passa 7 cm de cada lado do vitral, e as tachas ficam a 5 cm.
        private const float Margin = 0.14f;
        private const float PinOut = 0.05f;
        private const float KitOffset = 0.31f;

        [Tooltip("O cartão deitado: x é a largura do vitral, y a altura, com o pé do vitral no pivô.")]
        [SerializeField] private Transform _cartoon;

        [Tooltip("A folha: um quad de 1 × 1 m.")]
        [SerializeField] private Renderer _sheet;

        [Tooltip("As quatro tachas: os dois cantos do pé e os dois do alto.")]
        [SerializeField] private Transform[] _pins = new Transform[4];

        [Tooltip("Os painéis prontos, do pé ao alto (HTML: r.tablePanels).")]
        [SerializeField] private WindowPanelView[] _panels = new WindowPanelView[3];

        [Tooltip("A claridade dos painéis deitados (HTML: tableMat.color.setScalar(0.85)).")]
        [SerializeField] private float _panelBrightness = 0.85f;

        [Tooltip("O chumbo, o ferro de solda e a escova, que seguem a borda do cartão (HTML: r.kit).")]
        [SerializeField] private Transform _kit;

        [Tooltip("As pranchas atrás da pasta, na ordem em que aparecem.")]
        [SerializeField] private GameObject[] _boards = new GameObject[3];

        /// <summary>Põe na mesa o cartão de um vitral de <paramref name="width"/> × <paramref name="height"/> m.</summary>
        /// <param name="usedHeight">A parte da textura, a partir do alto, que o cartão ocupa.</param>
        public void ShowCartoon(float width, float height, float usedHeight)
        {
            Slide(_cartoon, -height / 2);
            Slide(_kit, -height / 2 + KitOffset);
            _sheet.transform.localPosition = new Vector3(0, height / 2, 0);
            _sheet.transform.localScale = new Vector3(width + Margin, height + Margin, 1);
            for (var i = 0; i < _pins.Length; i++)
            {
                var at = _pins[i].localPosition;
                at.x = (i % 2 == 0 ? -1 : 1) * (width / 2 + PinOut);
                at.y = i < 2 ? 0 : height;
                _pins[i].localPosition = at;
            }
            var props = new MaterialPropertyBlock();
            _sheet.GetPropertyBlock(props);
            props.SetVector(BaseMapStId, new Vector4(1, usedHeight, 0, 1 - usedHeight));
            _sheet.SetPropertyBlock(props);
        }

        /// <summary>Põe os painéis prontos sobre o cartão, ou nenhum (<paramref name="count"/> zero).</summary>
        public void ShowPanels(Texture art, int count, float width, float panelHeight)
        {
            for (var i = 0; i < _panels.Length; i++)
            {
                _panels[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                var at = _panels[i].transform.localPosition;
                at.y = i * panelHeight;
                _panels[i].transform.localPosition = at;
                _panels[i].Set(art, i, count, width, panelHeight);
                _panels[i].SetBrightness(_panelBrightness);
            }
        }

        /// <summary>Quantas pranchas aparecem atrás da pasta.</summary>
        public void ShowBoards(int count)
        {
            for (var i = 0; i < _boards.Length; i++) _boards[i].SetActive(i < count);
        }

        private static void Slide(Transform t, float x)
        {
            var at = t.localPosition;
            at.x = x;
            t.localPosition = at;
        }
    }
}
