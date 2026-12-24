using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>C10 · a faca de massa sobre o caixilho, com o rolinho de massa à frente do fio (HTML: H.knife, n.GWmFaca).</summary>
    public sealed class PuttyKnifeView : MonoBehaviour
    {
        // HTML: M.rz += d · 0,3 a cada quadro de 60 por segundo.
        private const float TurnPerSecond = 21.4f;

        [Tooltip("O rolinho de massa, que engorda com a velocidade (HTML: H.pRolo).")]
        [SerializeField] private Transform _roll;

        [Tooltip("O tamanho do rolinho com a faca parada, em metros.")]
        [SerializeField] private Vector3 _rollSize = new Vector3(0.068f, 0.024f, 0.024f);

        private float _angle;

        public bool Shown => gameObject.activeSelf;

        /// <summary>Põe a faca numa fração do contorno; ao aparecer, já virada para o lado certo.</summary>
        /// <param name="speed">De 0, parada, a 1 ou mais (HTML: vel).</param>
        /// <param name="front">Metros à frente do contorno (HTML: dz).</param>
        public void Place(PuttyOutline outline, double turns, int direction, double speed, float front)
        {
            var target = (float)outline.KnifeAngle(turns, direction, speed) * Mathf.Rad2Deg;
            _angle = Shown ? Mathf.LerpAngle(_angle, target, 1 - Mathf.Exp(-TurnPerSecond * Time.unscaledDeltaTime)) : target;
            var p = outline.PointAt(turns);
            transform.localPosition = new Vector3((float)p.x, (float)p.y, -front);
            // HTML: rotation.order "ZXY"; com o z invertido, o cabo se levanta para −z.
            transform.localRotation = Quaternion.AngleAxis(_angle, Vector3.forward)
                * Quaternion.AngleAxis(-(float)outline.KnifeLift(turns, speed) * Mathf.Rad2Deg, Vector3.right);
            var fat = 0.6f + 0.9f * Mathf.Clamp01((float)speed);
            _roll.localScale = new Vector3(_rollSize.x, _rollSize.y * fat, _rollSize.z * fat);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
