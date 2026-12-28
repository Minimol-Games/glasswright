using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Glasswright.House
{
    /// <summary>
    /// C05 · o desenho de uma janela projetado pelo sol, como cookie da luz. HTML: na.redraw. O sol a 16 m quase não abre:
    /// aqui os raios são paralelos, e a janela vira um paralelogramo no plano da luz. A matriz faz o caminho de volta, do
    /// plano da luz ao da janela, ao longo do raio.
    /// </summary>
    public sealed class SunCookie : IDisposable
    {
        private const int Size = 1024;

        // HTML: s * 1.12, a folga do cone em volta da diagonal do vão.
        private const float Margin = 1.12f;

        private static readonly int ToWindowId = Shader.PropertyToID("_ToWindow");
        private static readonly int SizesId = Shader.PropertyToID("_Sizes");

        private readonly Material _projector;
        private RenderTexture _texture;
        private Light _light;

        /// <param name="material">O material Glasswright/House/SunCookie; é copiado, para não mudar o do projeto.</param>
        public SunCookie(Material material) => _projector = new Material(material);

        /// <summary>Projeta a arte de um vão no plano xy do pai da luz, com a luz já no centro dele e apontada.</summary>
        public void Project(Light light, Texture art, float width, float height)
        {
            Release();
            var side = Mathf.Sqrt(width * width + height * height) * Margin;
            _texture = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
            {
                name = "SunCookie",
                wrapMode = TextureWrapMode.Clamp,
            };
            var sun = light.transform.localRotation;
            var r = sun * Vector3.right;
            var u = sun * Vector3.up;
            var f = sun * Vector3.forward;
            _projector.SetVector(ToWindowId, new Vector4(
                r.x - r.z * f.x / f.z, u.x - u.z * f.x / f.z,
                r.y - r.z * f.y / f.z, u.y - u.z * f.y / f.z));
            _projector.SetVector(SizesId, new Vector4(side, width, height));
            Graphics.Blit(art != null ? art : Texture2D.blackTexture, _texture, _projector);
            _light = light;
            light.cookie = _texture;
            light.GetComponent<UniversalAdditionalLightData>().lightCookieSize = new Vector2(side, side);
        }

        public void Release()
        {
            if (_texture == null) return;
            if (_light != null) _light.cookie = null;
            _texture.Release();
            Object.Destroy(_texture);
            _texture = null;
        }

        public void Dispose()
        {
            Release();
            Object.Destroy(_projector);
        }
    }
}
