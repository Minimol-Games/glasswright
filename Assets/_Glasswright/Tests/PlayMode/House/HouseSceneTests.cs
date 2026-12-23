using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Framework.Picking;
using Glasswright.House;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// Fase 4, primeira fatia: a cena da casa abre na loja; portas, Q/E (LB/RB) e Esc (B) trocam de cômodo por corte
    /// de câmera; cada cômodo tem as estações do HTML com caixa de clique e nome.
    /// HTML: K0 (L25883), em (L25869), stations de cada cômodo (Data/Html/scene).
    /// </summary>
    public sealed class HouseSceneTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";

        private HouseBootstrap _boot;
        private Keyboard _keyboard;
        private Gamepad _gamepad;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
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

        private string Current => _boot.Navigation.Current;

        private Hotspot Door(string target) =>
            _boot.House.Current.Hotspots.First(h => h.GetComponent<RoomDoor>()?.Target == target);

        private void AssertShowing(string id)
        {
            Assert.AreEqual(id, Current);
            var room = _boot.House.Find(id);
            Assert.AreSame(room, _boot.House.Current);
            foreach (var r in _boot.House.Rooms) Assert.AreEqual(r == room, r.gameObject.activeInHierarchy, r.Id);
            var cam = Camera.main.transform;
            Assert.That(Vector3.Distance(cam.position, room.CameraAnchor.position), Is.LessThan(1e-3f), "câmera no enquadramento do cômodo");
            Assert.AreEqual(room.FieldOfView, Camera.main.fieldOfView, 1e-3f);
        }

        [UnityTest]
        public IEnumerator Start_OpensInTheShop()
        {
            yield return LoadScene();

            AssertShowing(RoomIds.Shop);
            CollectionAssert.AreEquivalent(new[] { RoomIds.Shop }, _boot.State.VisitedRooms);
        }

        [UnityTest]
        public IEnumerator Rooms_HaveTheHtmlStationsWithClickBoxAndName()
        {
            yield return LoadScene();

            // HTML: frente 15, oficina 7, pátio 6 estações (Data/Html/scene/*.json)
            var expected = new[] { (RoomIds.Shop, 15), (RoomIds.Workshop, 7), (RoomIds.Yard, 6) };
            foreach (var (id, count) in expected)
            {
                var room = _boot.House.Find(id);
                Assert.IsNotNull(room, id);
                Assert.AreEqual(count, room.Hotspots.Count, id);
                foreach (var h in room.Hotspots)
                {
                    Assert.IsNotNull(h.GetComponent<BoxCollider>(), h.name);
                    Assert.IsFalse(h.Verb.IsEmpty, $"{h.name} sem nome");
                }
            }
        }

        [UnityTest]
        public IEnumerator QE_OnlyShopVisited_StaysAndShowsCaption()
        {
            yield return LoadScene();

            yield return Tap(_keyboard.eKey);

            AssertShowing(RoomIds.Shop);
            Assert.IsNotNull(_boot.Reading.Active, "legenda \"Q/E alternam entre cômodos já visitados\"");
        }

        [UnityTest]
        public IEnumerator Doors_WalkShopWorkshopYard_AndEscWalksBack()
        {
            yield return LoadScene();

            Door(RoomIds.Workshop).Activate();
            yield return null;
            AssertShowing(RoomIds.Workshop);

            Door(RoomIds.Yard).Activate();
            yield return null;
            AssertShowing(RoomIds.Yard);

            yield return Tap(_keyboard.escapeKey);
            AssertShowing(RoomIds.Workshop);

            yield return Tap(_gamepad.buttonEast);
            AssertShowing(RoomIds.Shop);

            yield return Tap(_keyboard.escapeKey);
            AssertShowing(RoomIds.Shop); // na loja, Esc é a pausa (E11)
        }

        [UnityTest]
        public IEnumerator QE_AndShoulders_CycleVisitedRooms()
        {
            yield return LoadScene();
            Door(RoomIds.Workshop).Activate();
            yield return null;
            Door(RoomIds.Yard).Activate();
            yield return null;

            yield return Tap(_keyboard.eKey);
            AssertShowing(RoomIds.Shop);

            yield return Tap(_keyboard.qKey);
            AssertShowing(RoomIds.Yard);

            yield return Tap(_gamepad.leftShoulder);
            AssertShowing(RoomIds.Workshop);

            yield return Tap(_gamepad.rightShoulder);
            AssertShowing(RoomIds.Yard);
        }

        [UnityTest]
        public IEnumerator Arrows_FocusOnlyTheCurrentRoomStations()
        {
            yield return LoadScene();
            Door(RoomIds.Workshop).Activate();
            yield return null;

            yield return Tap(_keyboard.rightArrowKey);

            Assert.IsNotNull(_boot.Input.Focused);
            CollectionAssert.Contains(_boot.House.Find(RoomIds.Workshop).Hotspots.ToList(), _boot.Input.Focused);
        }

        [UnityTest]
        public IEnumerator OffStations_TheCatBeforeAdasLetterAndTheEmptyWall_TakeNoFocus()
        {
            // HTML: o picking filtra e o bw pula a estação com off() (v6 A-06 no gato, !muroLista().length no muro).
            yield return LoadScene();
            var cat = _boot.House.Find(RoomIds.Shop).Station("gato");
            var mouse = Mouse.current;
            var over = (Vector2)Camera.main.WorldToScreenPoint(cat.GetComponentInChildren<Collider>().bounds.center);
            Move(mouse.position, over - Vector2.one * 40);
            yield return null;
            Move(mouse.position, over);
            yield return null;
            Assert.AreNotEqual(cat, _boot.Input.Focused, "o mouse passa pelo gato até a carta da Ada");
            foreach (var key in new[] { _keyboard.rightArrowKey, _keyboard.downArrowKey, _keyboard.leftArrowKey, _keyboard.upArrowKey })
            for (var i = 0; i < 6; i++)
            {
                yield return Tap(key);
                Assert.AreNotEqual(cat, _boot.Input.Focused, "as setas pulam o gato");
            }

            _boot.State.Ftue = 1;
            Move(mouse.position, over - Vector2.one * 40);
            yield return null;
            Move(mouse.position, over);
            yield return null;
            Assert.AreEqual(cat, _boot.Input.Focused, "depois da carta o gato entra em foco");

            Door(RoomIds.Workshop).Activate();
            yield return null;
            Door(RoomIds.Yard).Activate();
            yield return null;
            var wall = _boot.House.Find(RoomIds.Yard).Station("muro");
            var yard = _boot.House.Find(RoomIds.Yard).Hotspots.Count;
            for (var i = 0; i < yard + 2; i++)
            {
                yield return Tap(_keyboard.rightArrowKey);
                Assert.AreNotEqual(wall, _boot.Input.Focused, "o muro vazio fica desligado");
            }
        }
    }
}
