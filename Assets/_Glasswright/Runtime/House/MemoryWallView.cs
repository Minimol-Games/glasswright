using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C16 · o que há na parede de memórias além dos papéis: a placa Autochrome na frente da janela estreita, com a
    /// vista de perto, e as vistas de cada foto para quem chega pelo mapa. HTML: ln("memorias"), Ii e n.onHour.
    /// </summary>
    public sealed class MemoryWallView : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Tooltip("A placa Autochrome.")]
        [SerializeField] private Hotspot _plateSpot;

        [Tooltip("Clique em qualquer lugar com a placa de perto (HTML: anywhere).")]
        [SerializeField] private Hotspot _anywhereSpot;

        [Tooltip("A câmera na placa (HTML: pos Ii.x + 0,25 a 1,5 m, alvo Ii.x + 0,12).")]
        [SerializeField] private Transform _plateCamera;

        [Tooltip("A câmera em cada foto, na ordem das vagas (HTML: enter com focusEid, a 1,7 m).")]
        [SerializeField] private Transform[] _photoCameras = new Transform[0];

        [SerializeField] private Renderer _window;

        [SerializeField] private Renderer _plate;

        [Tooltip("A cor da janela de manhã, à tarde e à noite, em cor linear (HTML: winMat.color.setRGB, trazido para até 1 porque aqui não há o tone mapping).")]
        [SerializeField] private Vector3[] _windowColors = { new Vector3(0.95f, 0.95f, 1f), new Vector3(1f, 0.9f, 0.75f), new Vector3(0.1f, 0.16f, 0.36f) };

        [Tooltip("O brilho da placa contra a janela, nas mesmas horas (HTML: plateMat.color.setScalar).")]
        [SerializeField] private float[] _plateBrightness = { 1f, 1f, 0.3f };

        private MaterialPropertyBlock _block;

        public Hotspot PlateSpot => _plateSpot;

        public Hotspot AnywhereSpot => _anywhereSpot;

        public Transform PlateCamera => _plateCamera;

        /// <summary>A câmera de perto da foto da vaga, ou null se a vaga não tem.</summary>
        public Transform PhotoCamera(int slot) => slot >= 0 && slot < _photoCameras.Length ? _photoCameras[slot] : null;

        /// <summary>A luz que passa pela janela e pela placa na hora do dia.</summary>
        public void SetHour(int hour)
        {
            Tint(_window, _windowColors[hour]);
            Tint(_plate, Vector3.one * _plateBrightness[hour]);
        }

        // SetVector: o valor já é linear e o SetColor o converteria de sRGB.
        private void Tint(Renderer r, Vector3 linear)
        {
            _block ??= new MaterialPropertyBlock();
            r.GetPropertyBlock(_block);
            _block.SetVector(BaseColor, new Vector4(linear.x, linear.y, linear.z, 1));
            r.SetPropertyBlock(_block);
        }
    }
}
