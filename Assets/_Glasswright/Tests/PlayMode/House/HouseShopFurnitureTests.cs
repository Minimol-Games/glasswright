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
    /// C01, C04 · a porta da rua com a bandeira de vidro, os móveis, os papéis da parede de memórias e o gato. HTML: o bloco "porta" (ge.transomMat), a
    /// cadeira, a mesa do gramofone e a arandela (ge.gasGlass).
    /// </summary>
    public sealed class HouseShopFurnitureTests : InputTestFixture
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
            _room = _boot.House.Current.transform;
            yield return null;
        }

        private Renderer Part(string path)
        {
            var part = _room.Find(path);
            Assert.IsNotNull(part, path);
            return part.GetComponent<Renderer>();
        }

        private static Vector3 Light(Renderer r)
        {
            var props = new MaterialPropertyBlock();
            r.GetPropertyBlock(props);
            return props.GetVector("_BaseColor");
        }

        private static void AreClose(Vector3 expected, Vector3 actual, string message) =>
            Assert.Less(Vector3.Distance(expected, actual), 1e-3f, $"{message}: {actual}");

        [UnityTest]
        public IEnumerator Transom_AndGasLamp_FollowTheHour()
        {
            yield return LoadScene();
            var transom = Part("Stations/Station_StreetDoor/Model/Transom");
            var gas = Part("Scenery/Prop_GasLamp/Glass");
            AreClose(Vector3.one, Light(transom), "HTML: 0,25 + 0,6 × panel (1,25)");
            AreClose(new Vector3(0.55f, 0.53f, 0.5f), Light(gas), "apagada");

            _boot.House.SetHour(HouseHour.Night);
            yield return null;
            AreClose(Vector3.one * 0.454f, Light(transom), "HTML: 0,25 + 0,6 × panel (0,34)");
            AreClose(new Vector3(1.474f, 1.118f, 0.668f), Light(gas), "HTML: lamp 4,2");
        }

        [UnityTest]
        public IEnumerator Furniture_StandsWhereTheHtmlHasIt()
        {
            yield return LoadScene();
            Bounds In(string path)
            {
                var part = _room.Find(path);
                Assert.IsNotNull(part, path);
                var all = part.GetComponentsInChildren<Renderer>();
                var b = all[0].bounds;
                foreach (var r in all) b.Encapsulate(r.bounds);
                b.center -= _room.position;
                return b;
            }

            var door = In("Stations/Station_StreetDoor/Model");
            Assert.AreEqual(3.1f, door.size.y, 0.02f, "batente até 3,10 m");
            Assert.AreEqual(2.6f, door.center.x, 0.02f);
            var chair = In("Scenery/Prop_Chair");
            Assert.Less(Mathf.Abs(chair.min.y), 0.01f, "a cadeira pisa no chão");
            Assert.AreEqual(0.99f, chair.size.y, 0.03f, "HTML: encosto até 0,99 m");
            Assert.AreEqual(1.55f, chair.center.x, 0.15f);
            Assert.AreEqual(1.7f, chair.center.z, 0.15f);
            var table = In("Scenery/Prop_GramophoneTable");
            var gramophone = In("Stations/Station_Gramophone/Model");
            Assert.AreEqual(gramophone.min.y, table.max.y, 0.03f, "o gramofone apoia na mesa");
        }

        [UnityTest]
        public IEnumerator Gramophone_HasTheHorn_FacingTheCounter()
        {
            yield return LoadScene();
            var horn = _room.Find("Stations/Station_Gramophone/Model/Gramophone/Horn");
            Assert.IsNotNull(horn, "a corneta");
            var mesh = horn.GetComponent<MeshFilter>().sharedMesh;
            Assert.IsNotNull(mesh);
            // HTML: a boca a 0,558 do pescoço, na escala 1,75, com o gramofone virado 0,95 rad.
            var mouth = horn.TransformPoint(0, 0.558f, 0) - _room.position;
            Assert.Less(Vector3.Distance(new Vector3(-3.70f, 2.126f, -0.376f), mouth), 0.01f, mouth.ToString("F3"));
            var top = mesh.vertices.Max(v => horn.TransformPoint(v).y) - _room.position.y;
            Assert.AreEqual(2.55f, top, 0.02f, "a borda da boca");
        }

        [UnityTest]
        public IEnumerator Gramophone_TurnsWhileItPlays_WithTheColourOfTheRecord()
        {
            yield return LoadScene();
            var view = _room.GetComponentInChildren<ShopGramophoneView>(true);
            yield return null;
            ColorUtility.TryParseHtmlString("#e9e4d9", out var house);
            AreClose((Vector4)house.linear, Light(view.Label), "Manhã na Oficina");
            var before = view.Platter.localRotation;
            yield return new WaitForSeconds(0.1f);
            Assert.Greater(Quaternion.Angle(before, view.Platter.localRotation), 1, "tocando");

            _boot.State.RecordPlaying = false;
            _boot.State.RecordOnPlatter = "padaria";
            yield return null;
            yield return null;
            ColorUtility.TryParseHtmlString("#e7b24c", out var bakery);
            AreClose((Vector4)bakery.linear, Light(view.Label), "Valsa das Sete");
            before = view.Platter.localRotation;
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(0, Quaternion.Angle(before, view.Platter.localRotation), 0.01f, "parado");
        }

        [UnityTest]
        public IEnumerator OilLamp_StandsOnTheCounter_AndLightsAtNight()
        {
            yield return LoadScene();
            Assert.IsNull(_room.Find("Scenery/Prop_LampRoundTable"), "o abajur não é de 1907");
            var lamp = _room.Find("Scenery/Prop_OilLamp");
            Assert.IsNotNull(lamp);
            Assert.Less(Vector3.Distance(new Vector3(-2.75f, 0.98f, -1.45f), lamp.position - _room.position), 1e-3f);
            var low = float.MaxValue;
            var high = float.MinValue;
            foreach (var f in lamp.GetComponentsInChildren<MeshFilter>())
                foreach (var v in f.sharedMesh.vertices)
                {
                    var y = f.transform.TransformPoint(v).y - lamp.position.y;
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
            Assert.AreEqual(0, low, 2e-3f, "apoia no balcão");
            Assert.AreEqual(0.618f, high, 2e-3f, "HTML: a alça, 0,5 + 0,11 + 0,008");
            var glass = Part("Scenery/Prop_OilLamp/Glass");
            AreClose(new Vector3(0.55f, 0.53f, 0.5f), Light(glass), "apagada");
            _boot.House.SetHour(HouseHour.Night);
            yield return null;
            AreClose(new Vector3(1.474f, 1.118f, 0.668f), Light(glass), "HTML: lamp 4,2");
        }

        [UnityTest]
        public IEnumerator WorkshopNook_FillsTheDoorway_WithTheWindowOfTheHour()
        {
            yield return LoadScene();
            const string Nook = "Scenery/Prop_WorkshopNook/";
            var window = Part(Nook + "Window");
            Assert.Less(Vector3.Distance(new Vector3(-5.75f, 2.3f, 7.19f), window.bounds.center - _room.position), 1e-3f);
            AreClose(new Vector3(1.05f, 1.07f, 1.1f), Light(window), "HTML: alc 5");
            _boot.House.SetHour(HouseHour.Night);
            yield return null;
            AreClose(new Vector3(0.302f, 0.322f, 0.396f), Light(window), "HTML: alc 0,6");

            // Do balcão, tudo o que se vê pelo vão (z 2,1 a 3,9; 2,45 m) bate no canto da oficina.
            var walls = new[] { "Wall_Back", "Wall_Left", "Ceiling", "Floor" }.Select(n => Part(Nook + n).bounds).ToArray();
            var eye = _boot.House.Current.transform.position + new Vector3(0.1f, 2, -6.5f);
            foreach (var z in new[] { 2.2f, 3f, 3.8f })
                foreach (var y in new[] { 0.3f, 1.2f, 2.4f })
                {
                    var ray = new Ray(eye, _room.position + new Vector3(-4, y, z) - eye);
                    Assert.IsTrue(walls.Any(b => b.IntersectRay(ray)), $"buraco em z {z}, y {y}");
                }
        }

        [UnityTest]
        public IEnumerator MemoryWall_ShowsSixDifferentPapers()
        {
            yield return LoadScene();
            var pictures = new System.Collections.Generic.HashSet<Texture>();
            for (var i = 1; i <= 6; i++)
            {
                var paper = Part($"Stations/Station_MemoryWall/Model/Paper_{i}").sharedMaterial.GetTexture("_BaseMap");
                Assert.IsNotNull(paper, $"papel {i}");
                pictures.Add(paper);
            }
            Assert.AreEqual(6, pictures.Count);
        }

        [UnityTest]
        public IEnumerator Cat_HasEarsAndTail()
        {
            yield return LoadScene();
            const string Cat = "Stations/Station_Cat/Model/";
            var cat = _room.Find(Cat.TrimEnd('/'));
            Bounds Local(string part)
            {
                var r = Part(Cat + part);
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                Assert.IsNotNull(mesh, part);
                AssertFacesOut(mesh, part);
                return GeometryUtility.CalculateBounds(mesh.vertices, cat.worldToLocalMatrix * r.transform.localToWorldMatrix);
            }

            // HTML: esfera de 20 cm de raio, achatada em (1,5; 0,7; 1,05).
            Assert.Less(Vector3.Distance(new Vector3(0.6f, 0.28f, 0.42f), Local("Body").size), 0.01f);
            // HTML: cones de 7 cm na cabeça, que está a 15 cm do balcão.
            Assert.AreEqual(0.285f, Local("Ear_L").max.y, 0.002f);
            Assert.AreEqual(0.285f, Local("Ear_R").max.y, 0.002f);
            var tail = Local("Tail");
            Assert.AreEqual(0.06f, tail.center.y, 0.002f, "a cauda deita no balcão");
            Assert.AreEqual(-0.438f, tail.min.x, 0.003f, "HTML: −0,27 + 0,02 − (0,16 + 0,028)");
        }

        // pSphere1 e pCylinder1 têm raio 1: a peça sai com o dobro da grossura da esfera e do cilindro comuns.
        [UnityTest]
        public IEnumerator Primitives_AreTheOneMetreOnes()
        {
            yield return LoadScene();
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null) continue;
                Assert.AreNotEqual("pSphere1", mesh.name, filter.name);
                Assert.AreNotEqual("pCylinder1", mesh.name, filter.name);
            }
        }

        // Volume com sinal positivo e nenhuma aresta percorrida duas vezes no mesmo sentido: todas as faces para fora.
        private static void AssertFacesOut(Mesh mesh, string part)
        {
            var v = mesh.vertices;
            var t = mesh.triangles;
            var centre = mesh.bounds.center;
            var volume = 0f;
            var edges = new System.Collections.Generic.HashSet<(int, int)>();
            for (var i = 0; i < t.Length; i++)
                Assert.IsTrue(edges.Add((t[i], t[i % 3 == 2 ? i - 2 : i + 1])), $"{part}: face virada");
            for (var i = 0; i < t.Length; i += 3)
                volume += Vector3.Dot(v[t[i]] - centre, Vector3.Cross(v[t[i + 1]] - centre, v[t[i + 2]] - centre));
            Assert.Greater(volume, 0, $"{part}: faces viradas para dentro");
        }
    }
}
