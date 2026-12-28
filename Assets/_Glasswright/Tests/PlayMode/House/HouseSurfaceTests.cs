using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>C01, C02, C03 e C07: tábuas, alvenaria e lambris das salas. HTML: Sh, N0 e GWlambri.</summary>
    public sealed class HouseSurfaceTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator Load()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            yield return null;
        }

        private static void AssertSurface(Transform surface, string texture, float x, float y)
        {
            var m = surface.GetComponent<Renderer>().sharedMaterial;
            Assert.AreEqual(texture, m.GetTexture("_BaseMap")?.name, surface.name);
            Assert.AreEqual(new Vector2(x, y), m.GetTextureScale("_BaseMap"), surface.name);
        }

        [UnityTest]
        public IEnumerator Rooms_HaveTheBoardsAndTheMasonryOfTheHtml()
        {
            yield return Load();
            AssertSurface(_boot.House.Find(RoomIds.Shop).transform.Find("Shell/Floor"), "planks", 2.4f, 3);
            AssertSurface(_boot.House.Find(RoomIds.Workshop).transform.Find("Shell/Floor"), "planks", 2.6f, 3.4f);
            var yard = _boot.House.Find(RoomIds.Yard).transform;
            AssertSurface(yard.Find("Shell/Ground"), "masonry", 5, 6);
            AssertSurface(yard.Find("Shell/Path"), "masonry", 1.2f, 4.5f);
            AssertSurface(yard.Find("Shell/BrickRight"), "masonry", 2.5f, 1.6f);
            var clients = _boot.House.FindScreen(ScreenIds.Visit).GetComponentsInChildren<Glasswright.House.VisitRoom>(true);
            Assert.AreEqual(3, clients.Length);
            foreach (var room in clients) AssertSurface(room.transform.Find("Shell/Floor"), "planks", 2.2f, 2.6f);
        }

        [UnityTest]
        public IEnumerator Walls_HaveTheWainscotUpToOneMeter()
        {
            yield return Load();
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            var room = _boot.House.Current.transform;
            var camera = new GameObject("Probe").AddComponent<Camera>();
            var target = new RenderTexture(16, 128, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            camera.orthographic = true;
            camera.orthographicSize = 1;
            camera.targetTexture = target;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 0.4f;
            // A parede da esquerda, longe dos móveis: a face fica em x −4,5.
            camera.transform.SetPositionAndRotation(room.TransformPoint(new Vector3(-4.3f, 1, -6)), Quaternion.Euler(0, -90, 0));
            camera.Render();
            var before = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(16, 128, TextureFormat.RGBAFloat, false, true);
            read.ReadPixels(new Rect(0, 0, 16, 128), 0, 0);
            RenderTexture.active = before;
            var wood = read.GetPixels(0, 20, 16, 1).Aggregate((a, b) => a + b);
            var plaster = read.GetPixels(0, 108, 16, 1).Aggregate((a, b) => a + b);
            Object.Destroy(camera.gameObject);
            Object.Destroy(read);

            Assert.Greater(plaster.r, 0.01f, "a parede aparece");
            Assert.Less(wood.r, plaster.r * 0.6f, "a madeira é mais escura que o reboco");
            Assert.Greater(wood.r / wood.b, plaster.r / plaster.b * 2, "e mais quente");
        }
    }
}
