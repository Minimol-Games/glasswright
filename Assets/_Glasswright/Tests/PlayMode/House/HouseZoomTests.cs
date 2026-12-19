using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Framework.Reading;
using Glasswright.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// Estações "zoom": ativar leva a câmera ao enquadramento de perto, a estação vista faz a ação dela, as outras e Q/E
    /// não respondem, e Esc volta à vista do cômodo (HTML: Pf, em, K0).
    /// </summary>
    public sealed class HouseZoomTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            Assert.IsNotNull(_boot, "cena da casa sem o bootstrap");
            yield return null;
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button);
            yield return null;
            Release(button);
            yield return null;
        }

        private static void AssertCameraAt(Transform view, float fov, string what)
        {
            var cam = Camera.main;
            Assert.That(Vector3.Distance(cam.transform.position, view.position), Is.LessThan(1e-3f), what);
            Assert.That(Quaternion.Angle(cam.transform.rotation, view.rotation), Is.LessThan(0.1f), what);
            Assert.AreEqual(fov, cam.fieldOfView, 1e-3f, what);
        }

        [Test]
        public void ZoomStations_HaveTheHtmlFraming()
        {
            // As 13 estações "zoom" do HTML (frente, oficina, pátio) têm enquadramento de perto no prefab.
            var expected = new[]
            {
                (RoomIds.Shop, new[] { "quadro", "placa", "cal", "foto", "vidi", "lata", "vitr", "gato" }),
                (RoomIds.Workshop, new[] { "vidros", "forno" }),
                (RoomIds.Yard, new[] { "carroca", "egua", "muro" }),
            };
            foreach (var (room, ids) in expected)
            foreach (var id in ids)
            {
                var path = room switch
                {
                    RoomIds.Shop => "Assets/_Glasswright/Prefabs/House/Shop/Room_Shop.prefab",
                    RoomIds.Workshop => "Assets/_Glasswright/Prefabs/House/Workshop/Room_Workshop.prefab",
                    _ => "Assets/_Glasswright/Prefabs/House/Yard/Room_Yard.prefab",
                };
#if UNITY_EDITOR
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<Room>();
                var zoom = prefab.Station(id).GetComponent<StationZoom>();
                Assert.IsNotNull(zoom, $"{room}/{id} sem StationZoom");
                Assert.IsNotNull(zoom.View, $"{room}/{id} sem enquadramento");
#endif
            }
        }

        [UnityTest]
        public IEnumerator Lata_ZoomsWithTheBalance_EscGoesBackToTheRoom()
        {
            yield return LoadScene();
            _boot.State.Coins = 40;
            var room = _boot.House.Find(RoomIds.Shop);
            var tin = room.Station("lata");
            var zoom = tin.GetComponent<StationZoom>();

            tin.Activate();
            Assert.AreEqual(tin, _boot.House.Zoomed);
            AssertCameraAt(zoom.View, 28f, "de perto da lata");
            Assert.AreEqual(ReadingKind.Caption, _boot.Reading.Active?.Kind, "a legenda do saldo");

            // De perto, outra estação não responde e Q/E não trocam de cômodo.
            room.Station("cal").Activate();
            Assert.AreEqual(tin, _boot.House.Zoomed);
            _boot.State.VisitedRooms.Add(RoomIds.Workshop);
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
            Assert.AreEqual(tin, _boot.House.Zoomed);

            yield return Tap(_keyboard.escapeKey);
            Assert.IsNull(_boot.House.Zoomed);
            AssertCameraAt(room.CameraAnchor, room.FieldOfView, "de volta à loja");
            Assert.IsNull(_boot.Reading.Active, "a legenda fecha ao voltar");
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
        }

        [UnityTest]
        public IEnumerator Gato_ZoomFollowsTheSpot_AndChangingRoomLeavesTheZoom()
        {
            yield return LoadScene();
            var room = _boot.House.Find(RoomIds.Shop);
            var cat = room.Station("gato");
            var view = cat.GetComponent<StationZoom>().View;

            _boot.House.SetHour(1);
            _boot.SyncCat();
            // HTML: catSync, cam.pos = lugar + (-0,5; 0,75; 1,75) e cam.tgt = lugar + 0,2 em y (z espelhado).
            var spot = room.transform.InverseTransformPoint(cat.transform.position);
            Assert.That(Vector3.Distance(room.transform.InverseTransformPoint(view.position),
                spot + new Vector3(-0.5f, 0.75f, -1.75f)), Is.LessThan(1e-3f));

            cat.Activate();
            Assert.AreEqual(cat, _boot.House.Zoomed);
            AssertCameraAt(view, 34f, "de perto do gato");

            _boot.Navigation.Enter(RoomIds.Workshop);
            Assert.IsNull(_boot.House.Zoomed, "trocar de cômodo sai do zoom");
        }
    }
}
