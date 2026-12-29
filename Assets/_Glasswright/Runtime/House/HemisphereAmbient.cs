using UnityEngine;
using UnityEngine.Rendering;

namespace Glasswright.House
{
    /// <summary>
    /// C04 · a luz hemisférica do three.js como o ambiente trilight da cena. No HTML a irradiância (cor × intensidade)
    /// passa por BRDF_Lambert, que divide por pi; a conta é em cor linear, e o RenderSettings recebe sRGB.
    /// </summary>
    public static class HemisphereAmbient
    {
        /// <summary>Põe o céu, o chão e o horizonte entre os dois, com a intensidade do HTML.</summary>
        public static void Apply(Color sky, Color ground, float intensity)
        {
            var up = sky.linear * (intensity / Mathf.PI);
            var down = ground.linear * (intensity / Mathf.PI);
            RenderSettings.reflectionIntensity = 0; // o three.js não tem scene.environment: nada reflete o céu padrão da Unity
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = up.gamma;
            RenderSettings.ambientGroundColor = down.gamma;
            RenderSettings.ambientEquatorColor = Color.Lerp(up, down, 0.5f).gamma;
        }
    }
}
