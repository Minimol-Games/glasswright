using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C10 · a instalação sobre o cômodo da visita, que é a mesma cena no HTML (scene: H.scene, H.mode "instal"): os
    /// painéis encostados na parede e no vão, as barras de ferro, o pano atrás, a câmera de perto e a luz de trabalho.
    /// </summary>
    public sealed class InstallView : MonoBehaviour
    {
        // HTML: st(0.2, n.pane, e) com o pano atrás (e = 0).
        private const float CoveredBrightness = 0.2f;

        // HTML: H.work = workK · 2,6 · 1,2 na instalação, contra 2,2 na medição.
        private const float WorkLightRatio = 2.6f * 1.2f / 2.2f;

        [Tooltip("Ligado só durante a instalação.")]
        [SerializeField] private GameObject _root;

        [Tooltip("Os três painéis, de baixo para cima; os que o vitral não usa ficam desligados (HTML: H.panels).")]
        [SerializeField] private WindowPanelView[] _panels = new WindowPanelView[3];

        [Tooltip("\"Encaixar os painéis\", no painel de baixo (HTML: o rt de H.panels[0]).")]
        [SerializeField] private Hotspot _panelSpot;

        [Tooltip("As barras de ferro nas emendas, com 1 m de comprimento no y local (HTML: H.bars).")]
        [SerializeField] private Transform[] _bars = new Transform[2];

        [Tooltip("O pano de obra atrás do vão, um quad de 1 × 1 m pendurado pelo alto (HTML: H.curtain).")]
        [SerializeField] private Transform _cloth;

        [Tooltip("A câmera de perto, virada para o centro do vão (HTML: H.CAM.close).")]
        [SerializeField] private Transform _closeCamera;

        [Tooltip("A luz de trabalho sobre a janela (HTML: H.work).")]
        [SerializeField] private Light _workLight;

        [Tooltip("O z local da face da parede; a distância à frente dela vai para −z.")]
        [SerializeField] private float _wallZ = 3;

        [Tooltip("\"Massa no caixilho\", do tamanho da janela (HTML: o rt de H.frame).")]
        [SerializeField] private Hotspot _puttySpot;

        [Tooltip("A caixa do clique da massa.")]
        [SerializeField] private BoxCollider _puttyBox;

        [Tooltip("O cordão de massa, 7,5 cm à frente da parede.")]
        [SerializeField] private PuttyBeadView _bead;

        [Tooltip("A faca, filha do cordão.")]
        [SerializeField] private PuttyKnifeView _knife;

        [Tooltip("\"Descobrir a janela\", do tamanho do pano (HTML: o rt de H.curtainCloth).")]
        [SerializeField] private Hotspot _clothSpot;

        [Tooltip("A caixa do clique do pano.")]
        [SerializeField] private BoxCollider _clothBox;

        [Tooltip("Qualquer lugar da tela: \"Ver o cartão\" e \"Voltar para casa\" (HTML: anywhere).")]
        [SerializeField] private Hotspot _anywhereSpot;

        [Tooltip("A câmera da revelação (HTML: H.REVEAL).")]
        [SerializeField] private Transform _revealCamera;

        [Tooltip("A luz da janela descoberta.")]
        [SerializeField] private WindowRevealView _reveal;

        private InstallLayout _layout;
        private Texture _art;
        private float _workIntensity;

        public Hotspot PanelSpot => _panelSpot;
        public Hotspot PuttySpot => _puttySpot;
        public Hotspot ClothSpot => _clothSpot;
        public Hotspot AnywhereSpot => _anywhereSpot;
        public Transform RevealCamera => _revealCamera;
        public WindowRevealView Reveal => _reveal;

        /// <summary>O pano ainda está atrás do vão.</summary>
        public bool Covered => _cloth.gameObject.activeSelf;

        public PuttyBeadView Bead => _bead;
        public PuttyKnifeView Knife => _knife;

        /// <summary>O contorno por onde a massa corre.</summary>
        public PuttyOutline Outline { get; private set; }

        public Transform CloseCamera => _closeCamera;
        public float CloseFieldOfView => (float)_layout.CloseFieldOfView;
        public bool Shown => _root.activeSelf;

        /// <summary>O painel <paramref name="index"/>, de baixo para cima.</summary>
        public Transform Panel(int index) => _panels[index].transform;

        /// <summary>O centro de um anel do cordão na cena.</summary>
        public Vector3 PuttyPoint(int ring)
        {
            var p = Outline.Point(ring);
            return _bead.transform.TransformPoint(new Vector3((float)p.x, (float)p.y, 0));
        }

        /// <summary>Liga a instalação, com todos os painéis encostados na parede.</summary>
        /// <param name="layout">Onde cada coisa fica.</param>
        /// <param name="art">A arte acesa do vitral da encomenda.</param>
        /// <param name="outline">O contorno da massa.</param>
        /// <param name="bead">A massa que já está no contorno.</param>
        /// <param name="workLight">A intensidade da luz de trabalho do cômodo na medição.</param>
        public void Show(InstallLayout layout, Texture art, PuttyOutline outline, PuttyBead bead, float workLight)
        {
            _layout = layout;
            _art = art;
            _root.SetActive(true);
            _reveal.Hide();
            _cloth.gameObject.SetActive(true);
            for (var i = 0; i < _panels.Length; i++)
            {
                var used = i < layout.PanelCount;
                _panels[i].gameObject.SetActive(used);
                if (!used) continue;
                _panels[i].Set(art, i, layout.PanelCount, (float)layout.Width, (float)layout.PanelHeight);
                _panels[i].SetBrightness(CoveredBrightness);
                // HTML: rx −0,2 e ry −0,3, com o z invertido.
                Panel(i).localPosition = Local(layout.Leaning(i));
                Panel(i).localRotation = Quaternion.AngleAxis(0.2f * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(0.3f * Mathf.Rad2Deg, Vector3.up);
            }
            for (var i = 0; i < _bars.Length; i++)
            {
                _bars[i].gameObject.SetActive(i < layout.BarCount);
                if (i >= layout.BarCount) continue;
                _bars[i].localPosition = Local(layout.Bar(i));
                var scale = _bars[i].localScale;
                _bars[i].localScale = new Vector3(scale.x, (float)layout.Width + 0.06f, scale.z);
            }
            _cloth.localPosition = Local(layout.ClothTop);
            _cloth.localScale = new Vector3((float)layout.Width + 0.1f, (float)layout.Height + 0.1f, 1);
            Outline = outline;
            _bead.Show(outline, bead);
            _bead.SetGapVisible(false);
            _knife.Hide();
            // HTML: H.frame, a moldura com o vão no meio; 7 cm à frente, para a mão pegar também o vidro.
            _puttySpot.transform.localPosition = Local(new double3(layout.Center, 0.07));
            _puttyBox.size = new Vector3((float)layout.Width + 0.24f, (float)layout.Height + 0.24f, 0.02f);
            _clothSpot.transform.localPosition = Local(new double3(layout.Center, 0.09));
            _clothBox.size = new Vector3((float)layout.Width + 0.1f, (float)layout.Height + 0.1f, 0.02f);
            _revealCamera.localPosition = Local(layout.RevealCamera);
            _revealCamera.localRotation = Quaternion.LookRotation(Local(layout.RevealTarget) - _revealCamera.localPosition);
            _closeCamera.localPosition = Local(layout.CloseCamera);
            _closeCamera.localRotation = Quaternion.LookRotation(Local(new double3(layout.Center, 0)) - _closeCamera.localPosition);
            // HTML: H.work em (cx + 0,7; sill + 0,6·h; a 1,7 m da parede).
            _workLight.transform.localPosition = Local(new double3(layout.Center.x + 0.7, layout.Center.y + 0.1 * layout.Height, 1.7));
            _workIntensity = workLight * WorkLightRatio;
            SetWorkLight(0.3f);
        }

        /// <summary>Põe o painel no vão, sem a subida (decisão 6).</summary>
        public void Place(int index)
        {
            Panel(index).localPosition = Local(_layout.Placed(index));
            Panel(index).localRotation = Quaternion.identity;
        }

        /// <summary>A luz de trabalho, de 0 a 1: 0,3 ao chegar e 1 com os painéis no vão (HTML: H.workK).</summary>
        public void SetWorkLight(float amount) => _workLight.intensity = _workIntensity * amount;

        /// <summary>
        /// O pano sai e a janela acende: o sol, o halo, o feixe e o brilho do vidro, sem a queda nem a luz que cresce
        /// (decisão 6). HTML: n.GWpanoCai, com H.reveal = 1 e H.workK = 0.
        /// </summary>
        public void Uncover(int hour)
        {
            _cloth.gameObject.SetActive(false);
            SetWorkLight(0);
            _reveal.Show(_layout, _art, hour);
            for (var i = 0; i < _layout.PanelCount; i++) _panels[i].SetBrightness(_reveal.PaneBrightness);
        }

        public void Hide()
        {
            _reveal.Hide();
            _root.SetActive(false);
        }

        private Vector3 Local(double3 p) => new Vector3((float)p.x, (float)p.y, _wallZ - (float)p.z);
    }
}
