using System;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// O ambiente de um cômodo numa hora do dia (uma entrada do <c>ENV</c> do HTML, já convertida para a URP: cores
    /// em sRGB, intensidades com os fatores do C04 em <c>Docs/desvios.md</c>).
    /// </summary>
    [Serializable]
    public sealed class HourLighting
    {
        [Tooltip("Azimute do sol, em graus (HTML: az).")]
        public float Azimuth;

        [Tooltip("Elevação do sol, em graus (HTML: el).")]
        public float Elevation;

        [Tooltip("Cor do sol (HTML: sun).")]
        public Color SunColor = Color.white;

        [Tooltip("Intensidade do sol (HTML: sunI ÷ pi).")]
        public float SunIntensity = 1f;

        [Tooltip("Cor do céu da luz hemisférica (HTML: hemiSky).")]
        public Color AmbientSky = Color.white;

        [Tooltip("Intensidade da hemisférica, como no HTML (hemi).")]
        public float AmbientIntensity = 1f;

        [Tooltip("Cor lisa atrás de tudo: o céu do pátio (HTML: bg) ou o quase preto dos lugares fechados.")]
        public Color Backdrop = new Color32(0x0c, 0x0c, 0x0e, 0xff);

        [Tooltip("Intensidade de cada luz do cômodo, na ordem de RoomHourLighting.Lights (HTML: fill, front, lamp…).")]
        public float[] Intensities = new float[0];
    }
}
