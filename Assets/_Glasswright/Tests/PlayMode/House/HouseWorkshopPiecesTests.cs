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
    /// C02 · as peças da oficina no tamanho e no lugar do HTML: a lâmpada pendurada, a bancada de chumbo, as escadas, os
    /// rolos e o quadro de ferramentas com a prateleira das compras. HTML: o bloco da oficina (me.scene, NV.t6Tools).
    /// </summary>
    public sealed class HouseWorkshopPiecesTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Transform _room;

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
            _boot.Navigation.Enter(RoomIds.Workshop);
            _room = _boot.House.Current.transform;
            yield return null;
        }

        private Renderer Part(string path)
        {
            var part = _room.Find(path);
            Assert.IsNotNull(part, path);
            return part.GetComponent<Renderer>();
        }

        // Caixa do objeto e dos filhos, em relação à oficina.
        private Bounds Box(string path)
        {
            var part = _room.Find(path);
            Assert.IsNotNull(part, path);
            var box = new Bounds();
            var first = true;
            foreach (var r in part.GetComponentsInChildren<Renderer>())
            {
                Assert.IsNotNull(r.GetComponent<MeshFilter>().sharedMesh, r.name);
                var b = r.bounds;
                b.center -= _room.position;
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
            var top = Box("Scenery/Prop_LeadBench/Top");
            AreClose(new Vector3(0.7f, 0.06f, 2.4f), top.size, 0.01f, "HTML: 0,7 × 0,06 × E");
            AreClose(new Vector3(-4.13f, 0.9f, -0.55f), top.center, 0.01f, "bancada de chumbo");
            Assert.AreEqual(2.365f, Box("Scenery/Prop_LeadBench/Shelf").max.y, 0.01f, "prateleira dos potes");

            var lamp = Box("Scenery/Prop_WorkshopLamp");
            Assert.AreEqual(5.6f, lamp.max.y, 0.01f, "o fio vem do teto");
            Assert.AreEqual(0.6f, lamp.size.x, 0.01f, "HTML: cone de raio 0,3");
            Assert.AreEqual(1.25f, lamp.center.x, 0.01f, "HTML: Yt.x + 1,75");

            var steps = Box("Scenery/Prop_StepLadder");
            Assert.AreEqual(2.1f, steps.max.y, 0.05f, "HTML: r.fig");
            Assert.Less(Box("Scenery/Prop_WallLadder").max.x, -3.9f, "encostada na parede");
            Assert.Greater(Box("Scenery/Prop_WallLadder").max.y, 2.9f, "HTML: 3 m");

            var board = Box("Stations/Station_ToolBoard/Model/Board");
            AreClose(new Vector3(0.03f, 0.95f, 1.5f), board.size, 0.01f, "quadro de ferramentas");
            var drawing = Part("Stations/Station_ToolBoard/Model/Drawing");
            Assert.Less(drawing.bounds.center.x, board.min.x + _room.position.x, "o desenho fica para a sala");
            Assert.Less(Vector3.Dot(drawing.transform.forward, Vector3.left), 0, "e a face visível também");
        }

        [UnityTest]
        public IEnumerator GlassRack_LeavesTheToolBoardInSight()
        {
            yield return LoadScene();
            var rack = Box("Stations/Station_GlassRack/Model");
            Assert.AreEqual(2.5f, rack.size.z, 0.06f, "HTML: w = 2,5");
            Assert.AreEqual(2.75f, rack.center.z, 0.06f, "HTML: de -4 a -1,5");
            var board = Box("Stations/Station_ToolBoard/Model/Board");
            Assert.Greater(rack.min.z, board.max.z, "o quadro de ferramentas fica livre");
            var click = _room.Find("Stations/Station_GlassRack").GetComponent<Collider>().bounds;
            Assert.IsFalse(click.Intersects(_room.Find("Stations/Station_ToolBoard").GetComponent<Collider>().bounds), "cada um com o seu clique");
        }

        [UnityTest]
        public IEnumerator Lamp_IsLitOnlyAtNight()
        {
            yield return LoadScene();
            var glass = Part("Scenery/Prop_WorkshopLamp/Glass");
            var bulb = Part("Scenery/Prop_WorkshopLamp/Bulb");
            foreach (var hour in new[] { HouseHour.Morning, HouseHour.Afternoon })
            {
                _boot.House.SetHour(hour);
                yield return null;
                AreClose(new Vector3(0.55f, 0.53f, 0.5f), Light(glass), 1e-3f, "HTML: lampGlass com lamp 0");
            }
            _boot.House.SetHour(HouseHour.Night);
            yield return null;
            AreClose(new Vector3(1.65f, 1.245f, 0.665f), Light(glass), 1e-3f, "HTML: lamp 5,5");
            AreClose(Light(glass), Light(bulb), 1e-3f, "a chama acompanha");
        }

        [UnityTest]
        public IEnumerator ToolShelf_ShowsWhatWasBought_OnceItArrives()
        {
            yield return LoadScene();
            var model = _room.Find("Stations/Station_ToolBoard/Model");
            bool Shown(string id) => model.Find("Tool_" + id).gameObject.activeSelf;
            foreach (var id in new[] { "L01", "L02", "L03", "L04", "L05" }) Assert.IsFalse(Shown(id), id);

            _boot.State.OwnedTools.AddRange(new[] { "L04", "L05" });
            _boot.State.Package.Add("L05");
            _boot.Navigation.Enter(RoomIds.Shop);
            yield return null;
            _boot.Navigation.Enter(RoomIds.Workshop);
            yield return null;
            Assert.IsTrue(Shown("L04"), "a lupa chegou");
            Assert.IsFalse(Shown("L05"), "HTML: NV.pkgWay");
            Assert.IsFalse(Shown("L01"));
        }
    }
}
