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

        [Tooltip("Intensidade do sol (HTML: sunI × fator do cômodo).")]
        public float SunIntensity = 1f;

        [Tooltip("Cor do céu da luz hemisférica (HTML: hemiSky).")]
        public Color AmbientSky = Color.white;

        [Tooltip("Intensidade da hemisférica (HTML: hemi); multiplica o céu, o horizonte e o chão do ambiente.")]
        public float AmbientIntensity = 1f;

        [Tooltip("Intensidade de cada luz do cômodo, na ordem de RoomHourLighting.Lights (HTML: fill, front, lamp…).")]
        public float[] Intensities = new float[0];
    }
}
