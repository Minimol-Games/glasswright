using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C03 · as peças do pátio que mudam com a encomenda: os painéis no cavalete, o caixote aberto, fechado ou na
    /// charrete, e a carga de vidro. Tudo já está nos prefabs; aqui só liga, desliga e troca de lugar, por corte (decisão 6).
    /// HTML: We.sync, We.layout, hLoad, NV.galCaixoteVis e o cg da charrete.
    /// </summary>
    public sealed class YardOrderView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Header("Cavalete")]
        [Tooltip("Os três painéis, de baixo para cima (HTML: We.panels, em t.rackPose).")]
        [SerializeField] private WindowPanelView[] _panels = new WindowPanelView[3];

        [Tooltip("A claridade do vidro de manhã, à tarde e à noite (HTML: glass do ENV do pátio).")]
        [SerializeField] private float[] _panelBrightness = { 0.8f, 0.82f, 0.3f };

        [Header("Caixote")]
        [SerializeField] private Transform _crate;

        [Tooltip("A tampa no chão, com o caixote aberto.")]
        [SerializeField] private GameObject _lidOnGround;

        [Tooltip("A tampa e a etiqueta do caixote fechado.")]
        [SerializeField] private GameObject _closed;

        [Tooltip("Os pregos e o FRÁGIL da encomenda; o caixote de Bath não tem.")]
        [SerializeField] private GameObject _marks;

        [Header("Charrete")]
        [Tooltip("A charrete com a égua.")]
        [SerializeField] private GameObject _cart;

        [Tooltip("Onde o caixote fica na charrete (HTML: Rn.x − 0,1; Rn.bed; Rn.z + 0,03).")]
        [SerializeField] private Transform _cratePlace;

        [Tooltip("A caixa de palha com o vidro que chegou.")]
        [SerializeField] private GameObject _cargo;

        [Tooltip("A lâmina da cor do vidro comprado.")]
        [SerializeField] private Renderer _cargoGlass;

        private Vector3 _crateHome;
        private Quaternion _crateTurn;
        private bool _homeKnown;

        /// <summary>O que está à vista.</summary>
        public YardScene Scene { get; private set; }

        /// <summary>Mostra a cena do pátio.</summary>
        /// <param name="scene">O que mostrar.</param>
        /// <param name="cargoColor">A cor da família da carga.</param>
        public void Show(YardScene scene, Color cargoColor)
        {
            Scene = scene;
            if (!_homeKnown)
            {
                _crate.GetLocalPositionAndRotation(out _crateHome, out _crateTurn);
                _homeKnown = true;
            }
            var onCart = scene.Crate == CratePlace.OnCart;
            if (onCart) _crate.SetPositionAndRotation(_cratePlace.position, _cratePlace.rotation);
            else _crate.SetLocalPositionAndRotation(_crateHome, _crateTurn);
            _crate.gameObject.SetActive(scene.Crate != CratePlace.Gone);
            _lidOnGround.SetActive(scene.Crate == CratePlace.Open);
            _closed.SetActive(onCart || scene.Crate == CratePlace.Closed);
            _marks.SetActive(scene.CrateMarked);

            _cart.SetActive(scene.CartHere);
            _cargo.SetActive(scene.CargoFamily != null);
            if (scene.CargoFamily == null) return;
            var block = new MaterialPropertyBlock();
            cargoColor.a = _cargoGlass.sharedMaterial.GetColor(BaseColorId).a;
            block.SetColor(BaseColorId, cargoColor);
            _cargoGlass.SetPropertyBlock(block);
        }

        /// <summary>Põe no cavalete os painéis do vitral, ou nenhum (<paramref name="count"/> zero).</summary>
        public void ShowPanels(Texture art, int count, float width, float panelHeight, int hour)
        {
            for (var i = 0; i < _panels.Length; i++)
            {
                _panels[i].gameObject.SetActive(i < count);
                if (i >= count) continue;
                _panels[i].Set(art, i, count, width, panelHeight);
                _panels[i].SetBrightness(_panelBrightness[HouseHour.Wrap(hour)]);
            }
        }
    }
}
