using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Picking;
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
    /// C11 · a estação da correspondência abre a tela 3D da mesa do correio (vista de cima, ortográfica), com a pilha
    /// de cartas no canto; Esc volta à loja, e a mesa vazia marca o correio lido e volta sozinha.
    /// HTML: ln("correio") (camDef, n.refreshPile, enter, n.finish), Pf → Ls, tv.
    /// </summary>
    public sealed class HouseMailScreenTests : InputTestFixture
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

        private Hotspot MailStation() => _boot.House.Find(RoomIds.Shop).Station("cor");

        [UnityTest]
        public IEnumerator MailStation_OpensTheDeskWithThePile_EscGoesBackToTheShop()
        {
            yield return LoadScene();
            _boot.State.Mail.Clear();
            for (var i = 0; i < 6; i++) _boot.State.Mail.Add(MailItem.LetterFrom("ada2"));

            MailStation().Activate();

            Assert.AreEqual(ScreenIds.Mail, _boot.Navigation.Screen);
            var screen = _boot.House.CurrentScreen;
            Assert.IsNotNull(screen, "a tela da correspondência na cena");
            Assert.IsTrue(screen.gameObject.activeInHierarchy);
            foreach (var r in _boot.House.Rooms) Assert.IsFalse(r.gameObject.activeSelf, $"{r.Id} desligado");
            var cam = Camera.main;
            Assert.IsTrue(cam.orthographic, "vista de cima ortográfica (HTML: camDef.ortho)");
            Assert.AreEqual(0.525f, cam.orthographicSize, 1e-4f);
            Assert.That(Vector3.Angle(cam.transform.forward, Vector3.down), Is.LessThan(0.1f));
            Assert.AreEqual(4, screen.GetComponent<MailDeskView>().VisibleSheets, "a pilha mostra no máximo 4 folhas");

            // Na tela, Q/E não trocam de cômodo.
            _boot.State.VisitedRooms.Add(RoomIds.Workshop);
            yield return Tap(_keyboard.eKey);
            Assert.AreEqual(ScreenIds.Mail, _boot.Navigation.Screen);

            yield return Tap(_keyboard.escapeKey);
            Assert.IsNull(_boot.Navigation.Screen);
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
            Assert.IsFalse(screen.gameObject.activeSelf, "a tela desliga ao voltar");
            Assert.IsFalse(cam.orthographic, "a loja volta em perspectiva");
            Assert.IsTrue(_boot.House.Find(RoomIds.Shop).gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator MailStation_EmptyDesk_MarksTheMailReadAndGoesBackAlone()
        {
            yield return LoadScene();
            _boot.State.Mail.Clear();
            _boot.State.MailDone = false;

            MailStation().Activate();
            Assert.AreEqual(0, _boot.House.CurrentScreen.GetComponent<MailDeskView>().VisibleSheets);

            yield return new WaitForSeconds(HouseBootstrap.MailEnterDelay + 0.1f);
            Assert.IsTrue(_boot.State.MailDone, "a mesa vazia lê o correio do dia (HTML: n.finish)");
            Assert.AreEqual(ScreenIds.Mail, _boot.Navigation.Screen, "a tela espera 1,4 s antes de sair");

            yield return new WaitForSeconds(HouseBootstrap.MailLeaveDelay + 0.1f);
            Assert.IsNull(_boot.Navigation.Screen, "volta sozinha à loja");
            Assert.AreEqual(RoomIds.Shop, _boot.Navigation.Current);
        }
    }
}
