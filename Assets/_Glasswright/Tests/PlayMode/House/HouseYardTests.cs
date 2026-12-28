using System.Collections;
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
    /// <summary>
    /// C03, C04 · as peças do pátio no tamanho e no lugar do HTML: portas da oficina, arco do portão, charrete, caixote,
    /// barril e palha; os lampiões e o fundo da porta seguem a hora. HTML: o bloco do pátio (We.scene, We.apply).
    /// </summary>
    public sealed class HouseYardTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Transform _yard;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            _boot.Navigation.Enter(RoomIds.Yard);
            _yard = _boot.House.Current.transform;
            yield return null;
        }

        private Renderer Part(string path)
        {
            var part = _yard.Find(path);
            Assert.IsNotNull(part, path);
            return part.GetComponent<Renderer>();
        }

        // Caixa do objeto e dos filhos, em relação ao pátio.
        private Bounds Box(string path)
        {
            var part = _yard.Find(path);
            Assert.IsNotNull(part, path);
            var box = new Bounds();
            var first = true;
            foreach (var r in part.GetComponentsInChildren<Renderer>())
            {
                Assert.IsNotNull(r.GetComponent<MeshFilter>().sharedMesh, r.name);
                var b = r.bounds;
                b.center -= _yard.position;
                if (first) box = b;
                else box.Encapsulate(b);
                first = false;
            }
            return box;
        }

        private static void AreClose(Vector3 expected, Vector3 actual, float tolerance, string message) =>
            Assert.Less(Vector3.Distance(expected, actual), tolerance, $"{message}: {actual}");

        private static Vector3 Light(Renderer r)
        {
            var props = new MaterialPropertyBlock();
            r.GetPropertyBlock(props);
            return props.GetVector("_BaseColor");
        }

        [UnityTest]
        public IEnumerator Pieces_HaveTheHtmlSizeAndPlace()
        {
            yield return LoadScene();
            var crate = Box("Stations/Station_Crate/Model/Crate");
            AreClose(new Vector3(1.9f, 0.92f, 0.834f), crate.size, 0.01f, "HTML: fn 1,9 × 0,92 × 0,78 e as travessas");
            AreClose(new Vector3(-0.2f, 0.46f, -1.2f), crate.center, 0.01f, "caixote");

            var arch = Box("Stations/Station_Gate/Model/Gate/Arch/Arc_Outer");
            Assert.AreEqual(4.735f, arch.max.y, 0.01f, "HTML: v + 0,5 + p/2 + 0,2 + 0,035");
            Assert.AreEqual(3, arch.min.y, 0.05f, "o arco nasce nos pilares");
            Assert.AreEqual(3.47f, arch.size.x, 0.02f);

            var rim = Box("Stations/Station_Cart/Model/Cart/Wheel_L/Rim");
            Assert.AreEqual(1.25f, rim.size.y, 0.01f, "HTML: 2 × (0,58 + 0,045)");
            Assert.AreEqual(0.62f, rim.center.y, 0.01f);

            var barrel = Box("Scenery/Prop_YardBarrel/Staves");
            AreClose(new Vector3(1.75f, 0.41f, -0.75f), barrel.center, 0.01f, "barril");
            Assert.Less(Box("Scenery/Prop_StrawPile").max.y, 0.45f, "a palha é um monte baixo");
        }

        [UnityTest]
        public IEnumerator WorkshopLeaves_StandAtBothSidesOfTheDoorway()
        {
            yield return LoadScene();
            var left = Box("Stations/Station_WorkshopEntrance/Model/Doorway/Leaf_L/Planks");
            var right = Box("Stations/Station_WorkshopEntrance/Model/Doorway/Leaf_R/Planks");
            Assert.AreEqual(3.175f, left.center.z, 0.01f, "HTML: l − 0,2 − 0,475");
            Assert.AreEqual(-0.075f, right.center.z, 0.01f, "HTML: c + 0,2 + 0,475");
        }

        [UnityTest]
        public IEnumerator Lanterns_AndTheRoomBehindTheDoor_FollowTheHour()
        {
            yield return LoadScene();
            var lamps = new[]
            {
                Part("Stations/Station_Gate/Model/Gate/Arch/Lantern"), Part("Scenery/Prop_WallLantern/Glass"),
                Part("Scenery/Prop_StreetLamp/Glass"),
            };
            var inside = Part("Stations/Station_WorkshopEntrance/Model/Doorway/Inside");
            _boot.House.SetHour(HouseHour.Morning);
            yield return null;
            foreach (var lamp in lamps) AreClose(new Vector3(0.676f, 0.585f, 0.427f), Light(lamp), 1e-3f, "HTML: lamp 0,35");
            AreClose(Vector3.one * 0.875f, Light(inside), 1e-3f, "HTML: 0,62 + 0,34 × 0,75");

            _boot.House.SetHour(HouseHour.Night);
            yield return null;
            foreach (var lamp in lamps) AreClose(new Vector3(1.58f, 1.15f, 0.54f), Light(lamp), 1e-3f, "HTML: lamp 6");
            AreClose(Vector3.one * 1.1825f, Light(inside), 1e-3f, "HTML: 0,62 + 0,75 × 0,75");
        }

        [UnityTest]
        public IEnumerator Sky_IsTheHtmlColourOfEachHour_AndDarkIndoors()
        {
            yield return LoadScene();
            var camera = Camera.main;
            Assert.AreEqual(CameraClearFlags.SolidColor, camera.clearFlags);
            _boot.House.SetHour(HouseHour.Morning);
            Assert.AreEqual(new Color32(0xbc, 0xcb, 0xd9, 0xff), (Color32)camera.backgroundColor, "HTML: bg 12372953");
            _boot.House.SetHour(HouseHour.Night);
            Assert.AreEqual(new Color32(0x14, 0x1a, 0x28, 0xff), (Color32)camera.backgroundColor, "HTML: bg 1317416");
            _boot.Navigation.Enter(RoomIds.Shop);
            Assert.AreEqual(new Color32(0x0c, 0x0c, 0x0e, 0xff), (Color32)camera.backgroundColor, "HTML: background 789518");
        }
    }
}
