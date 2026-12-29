using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.House;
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

        // A malha do Kenney não é legível em Play; o Editor a lê mesmo assim.
        private static Vector3[] Vertices(Mesh mesh)
        {
#if UNITY_EDITOR
            using var data = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertices = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(vertices);
            return vertices.ToArray();
#else
            return mesh.vertices;
#endif
        }

        [UnityTest]
        public IEnumerator Kettle_RestsOnTheStove()
        {
            yield return LoadScene();
            var stove = _room.Find("Stations/Station_Stove/Model/Prop_KitchenStove");
            // Sem o espelho de trás, que passa da altura das bocas.
            var top = Vertices(stove.GetComponent<MeshFilter>().sharedMesh)
                .Select(v => stove.TransformPoint(v) - _room.position).Where(v => v.z < 4.11f).Max(v => v.y);
            Assert.AreEqual(1.8f, top, 0.005f, "HTML: tampo a 1,8 m");
            Assert.AreEqual(top, Box("Stations/Station_Stove/Model/Kettle").min.y, 0.01f, "a chaleira se apoia no fogão");
        }

        [UnityTest]
        public IEnumerator Stove_BreathesAndSteams_UnlessMotionIsReduced()
        {
            yield return LoadScene();
            var stove = _room.GetComponentInChildren<StoveView>();
            stove.enabled = false;
            stove.enabled = true;
            Assert.AreSame(_boot.House.Current.Lighting.Lights[5], stove.Light, "HTML: me.ovenL");
            float low = 9, high = 0;
            for (var i = 0; i < 60; i++)
            {
                stove.Step(0.1);
                low = Mathf.Min(low, stove.Light.intensity);
                high = Mathf.Max(high, stove.Light.intensity);
            }
            Assert.AreEqual(0.5f / Mathf.PI, low, 1e-3f, "HTML: 0,5");
            Assert.AreEqual(0.68f / Mathf.PI, high, 1e-3f, "HTML: 0,68");
            Assert.IsFalse(stove.Puffs.Any(p => p.enabled), "sem ferver não há vapor");

            stove.Boil();
            stove.Step(1.6);
            Assert.AreEqual(7, stove.Puffs.Count(p => p.enabled), "HTML: 7 nuvens");
            AreClose(new Vector3(-3.37f, 1.98f + 0.49f, 3.8f), stove.Puffs[0].transform.position - _room.position, 0.01f, "a primeira já subiu 0,49 m");
            Assert.Greater(stove.Light.intensity, high, "a brasa aviva");
            stove.Step(1.7);
            Assert.IsFalse(stove.Boiling);
            Assert.IsFalse(stove.Puffs.Any(p => p.enabled));

            _boot.House.HoldDust(true);
            stove.Boil();
            stove.Step(1);
            Assert.IsFalse(stove.Boiling, "movimento reduzido");
            Assert.AreEqual(0.59f / Mathf.PI, stove.Light.intensity, 1e-4f);
        }

        [UnityTest]
        public IEnumerator YardDoor_StandsOpen_OnTheGroundOutside()
        {
            yield return LoadScene();
            const string Yard = "Scenery/Prop_YardGlimpse";
            var ground = Box(Yard + "/Ground");
            AreClose(new Vector3(6, 0, 5), ground.size, 0.01f, "HTML: 6 × 5");
            AreClose(new Vector3(3.15f, 0.003f, 7.2f), ground.center, 0.01f, "HTML: i − 2,7");
            AreClose(new Vector3(3.5f, 0.55f, 6.7f), Box(Yard + "/Wheel").center, 0.01f, "a roda da charrete");
            AreClose(new Vector3(3.35f, 1, 7.25f), Box(Yard + "/CartBed").center, 0.01f, "a carroceria");
            var leaf = Box(Yard + "/DoorLeaf");
            Assert.AreEqual(2.65f, leaf.size.y, 0.01f, "HTML: h − 0,1");
            Assert.Less(leaf.max.z, 4.5f, "aberta para dentro da oficina");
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
