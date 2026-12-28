using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C01, C04 · uma peça que brilha por conta própria com a claridade de cada hora do dia: a bandeira da porta da rua e
    /// o vidro da arandela. HTML: ge.transomMat e ge.gasGlass no apply da loja.
    /// </summary>
    public sealed class HourTint : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("A luz do cômodo, que diz a hora do dia.")]
        [SerializeField] private RoomHourLighting _lighting;

        [SerializeField] private Renderer _target;

        [Tooltip("A claridade na manhã, na tarde e na noite, em cor linear; passa de 1 no que está aceso.")]
        [SerializeField] private Vector3[] _light = { Vector3.one, Vector3.one, Vector3.one };

        private MaterialPropertyBlock _props;
        private int _hour = -1;

        private void LateUpdate()
        {
            var hour = _lighting.Hour < 0 ? 0 : _lighting.Hour;
            if (hour == _hour) return;
            _hour = hour;
            _props ??= new MaterialPropertyBlock();
            var light = _light[hour];
            _props.SetVector(BaseColorId, new Vector4(light.x, light.y, light.z, 1));
            _target.SetPropertyBlock(_props);
        }
    }
}
