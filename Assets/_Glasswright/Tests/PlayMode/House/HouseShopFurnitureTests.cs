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
