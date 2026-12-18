using System.Collections.Generic;
using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// A luz de um cômodo nas três horas do dia (C04): o sol (direção, cor, intensidade), as luzes do cômodo e a cor
    /// do ambiente. Os valores ficam no Inspector, um por hora. HTML: o <c>apply</c> de cada cômodo com <c>ENV[hora]</c>
    /// (loja L12090, oficina L13470, pátio L14140); a troca de hora é por corte (decisão 6: sem o tween de 1,6 s).
    /// </summary>
    public sealed class RoomHourLighting : MonoBehaviour
    {
        [Tooltip("A luz do sol do cômodo.")]
        [SerializeField] private Light _sun;

        [Tooltip("Guinada do sol com azimute 0 (180 na loja e na oficina, 0 no pátio); ver HouseHour.SunEuler.")]
        [SerializeField] private float _yawOffset = 180f;

        [Tooltip("As outras luzes do cômodo que mudam com a hora, na ordem das intensidades de cada hora.")]
        [SerializeField] private Light[] _lights = new Light[0];

        [Tooltip("Cor do chão da luz hemisférica (HTML: groundColor #8a6a4a), multiplicada pela intensidade da hora.")]
        [SerializeField] private Color _ground = new Color(0.541f, 0.416f, 0.29f);

        [Tooltip("Manhã, tarde e noite (HTML: ENV[0], ENV[1], ENV[2]).")]
        [SerializeField] private HourLighting[] _hours = new HourLighting[HouseHour.Count];

        public Light Sun => _sun;

        public IReadOnlyList<Light> Lights => _lights;

        public IReadOnlyList<HourLighting> Hours => _hours;

        /// <summary>A hora aplicada por último.</summary>
        public int Hour { get; private set; } = -1;

        /// <summary>Põe o sol e as luzes do cômodo na hora.</summary>
        public void Apply(int hour)
        {
            Hour = HouseHour.Wrap(hour);
            var h = _hours[Hour];
            if (_sun != null)
            {
                var e = HouseHour.SunEuler(h.Azimuth, h.Elevation, _yawOffset);
                _sun.transform.rotation = Quaternion.Euler((float)e.x, (float)e.y, 0f);
                _sun.color = h.SunColor;
                _sun.intensity = h.SunIntensity;
            }
            for (var i = 0; i < _lights.Length && i < h.Intensities.Length; i++)
                if (_lights[i] != null) _lights[i].intensity = h.Intensities[i];
        }

        /// <summary>
        /// Ambiente trilight da cena na hora aplicada: céu e chão da hemisférica vezes a intensidade, e o horizonte
        /// entre os dois.
        /// </summary>
        public void ApplyAmbient()
        {
            var h = _hours[Hour < 0 ? 0 : Hour];
            var sky = h.AmbientSky * h.AmbientIntensity;
            var ground = _ground * h.AmbientIntensity;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, ground, 0.5f);
        }
    }
}
