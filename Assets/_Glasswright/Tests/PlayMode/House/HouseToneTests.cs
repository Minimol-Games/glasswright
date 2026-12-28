using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Framework.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>C04: o tom final da casa. HTML: NeutralToneMapping e #gwViw.</summary>
    public sealed class HouseToneTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        // Os valores saem da fórmula do HTML (NeutralToneMapping, exposição 1).
        [TestCase(0.02f, 0.02f, 0.02f, 0.0025f, 0.0025f, 0.0025f)]
        [TestCase(0.5f, 0.3f, 0.1f, 0.46f, 0.26f, 0.06f)]
        [TestCase(1.5f, 1.2f, 0.8f, 0.93872f, 0.75982f, 0.52129f)]
        public void Tone_MatchesTheHtml(float r, float g, float b, float toR, float toG, float toB)
        {
            var c = Render(new Color(r, g, b), 0, 0);
            Assert.AreEqual(toR, c.r, 2e-3f);
            Assert.AreEqual(toG, c.g, 2e-3f);
            Assert.AreEqual(toB, c.b, 2e-3f);
        }

        [Test]
        public void Vignette_WarmsTheCorners_NotTheCenter()
        {
            var gray = new Color(0.3f, 0.3f, 0.3f);
            Assert.AreEqual(0.26f, Render(gray, 1, 32).g, 2e-3f, "o centro fica como está");
            var corner = Render(gray, 1, 0);
            Assert.Less(corner.r, 0.22f);
            Assert.Greater(corner.r, corner.b, "o canto puxa para o marrom");
        }

        private static Color Render(Color input, float vignette, int pixel)
        {
            const int size = 64;
            var source = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true);
            source.SetPixel(0, 0, input);
            source.Apply();
            var target = new RenderTexture(size, size, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var material = new Material(Shader.Find("Glasswright/Screen/NeutralTone"));
            material.SetTexture("_BlitTexture", source);
            material.SetVector("_BlitScaleBias", new Vector4(1, 1, 0, 0));
            Shader.SetGlobalFloat("_GwVignette", vignette);
            var before = RenderTexture.active;
            Graphics.SetRenderTarget(target);
            material.SetPass(0);
            Graphics.DrawProceduralNow(MeshTopology.Triangles, 3);
            var read = new Texture2D(size, size, TextureFormat.RGBAFloat, false, true);
            read.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = before;
            var c = read.GetPixel(pixel, pixel);
            Object.Destroy(source);
            Object.Destroy(read);
            Object.Destroy(material);
            target.Release();
            return c;
        }

        [UnityTest]
        public IEnumerator HouseCamera_HasTheTone_WithTheVignetteOffThePapers()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            var boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
            var tone = Object.FindAnyObjectByType<NeutralToneCamera>();
            Assert.IsNotNull(tone, "a câmera da casa sem o tom");
            Assert.IsTrue(tone.Vignette);

            boot.House.ShowScreen(ScreenIds.Map);
            Assert.IsFalse(tone.Vignette, "HTML: body.gwPaper no mapa");
            var shop = boot.House.Show(RoomIds.Shop);
            Assert.IsTrue(tone.Vignette);

            Assert.IsTrue(boot.House.Zoom(shop.Station("quadro")));
            Assert.IsFalse(tone.Vignette, "HTML: body.gwPaper de perto no quadro");
            boot.House.Unzoom();
            Assert.IsTrue(tone.Vignette);
        }
    }
}
