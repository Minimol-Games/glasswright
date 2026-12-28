using System.Collections;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.House;
using Glasswright.Core.State;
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
    /// C03, C15 · o pátio mostra em que ponto a encomenda está: painéis no cavalete, caixote fechado e na charrete, e a
    /// carga de vidro. HTML: We.sync, We.layout, hLoad, NV.galCaixoteVis e o cg da charrete.
    /// </summary>
    public sealed class HouseYardOrderTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";
        private const string Crate = "Stations/Station_Crate/Model/Crate";
        private const string Cart = "Stations/Station_Cart/Model/Cart";
        private const string Panels = "Scenery/Prop_YardEasel/Panels/Panel_";

        private HouseBootstrap _boot;
        private Transform _yard;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene(string order, PanelsLocation panels)
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale("pt-BR");
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Day = 2;
            if (order != null)
            {
                s.CurrentOrder = order;
                s.Accepted = s.Measured = s.Built = s.Lit = true;
                s.Orders[order] = OrderStage.Built;
            }
            s.Panels = panels;
            _boot.Navigation.Enter(RoomIds.Yard);
            _yard = _boot.House.Current.transform;
            yield return null;
            yield return null;
        }

        private GameObject Part(string path)
        {
            var part = _yard.Find(path);
            Assert.IsNotNull(part, path);
            return part.gameObject;
        }

        private bool Seen(string path) => Part(path).activeInHierarchy;

        private void FinishSpeech()
        {
            var clock = Time.realtimeSinceStartupAsDouble;
            for (var i = 0; i < 2 && _boot.Reading.Active is { InBalloon: true }; i++) _boot.Reading.Advance(clock += 5);
        }

        [UnityTest]
        public IEnumerator EmptyYard_HasTheOpenCrate_AndNoPanelsOrCargo()
        {
            yield return LoadScene(null, PanelsLocation.None);
            Assert.IsTrue(Seen(Crate));
            Assert.IsTrue(Seen("Stations/Station_Crate/Model/Lid"));
            Assert.IsFalse(Seen(Crate + "/Closed"));
            Assert.IsFalse(Seen(Crate + "/Marks"));
            Assert.IsFalse(Seen(Cart + "/Cargo"), "HTML: a caixa de vidro só com de.vid.carga");
            for (var i = 0; i < 3; i++) Assert.IsFalse(Seen(Panels + i));
        }

        [UnityTest]
        public IEnumerator BuiltOrder_LeansItsPanelsOnTheEasel_InTheRealSize()
        {
            yield return LoadScene("E01", PanelsLocation.Yard);
            Assert.IsTrue(Seen(Panels + 0));
            Assert.IsTrue(Seen(Panels + 1));
            Assert.IsFalse(Seen(Panels + 2), "o vitral da Lucy tem dois painéis");
            var shape = _boot.Content.StainedGlassShape(_boot.Content.OrderStainedGlass("E01"));
            var glass = Part(Panels + 0).GetComponentInChildren<Renderer>();
            Assert.AreEqual(shape.Width * GlassRules.MetersPerPixel, glass.transform.lossyScale.x, 1e-3, "1 px = 1,5 mm");
            Assert.AreEqual(shape.Height * GlassRules.MetersPerPixel / 2, glass.transform.lossyScale.y, 1e-3);
            foreach (var c in Part(Panels + 0).GetComponentsInChildren<Collider>()) Assert.IsFalse(c.enabled, "o clique é do caixote");

            var block = new MaterialPropertyBlock();
            glass.GetPropertyBlock(block);
            Assert.IsNotNull(block.GetTexture("_MainTex"), "a arte do vitral");
            Assert.AreEqual(0.8f, block.GetFloat("_Brightness"), 1e-4f, "HTML: glass da manhã");
            _boot.House.SetHour(HouseHour.Night);
            yield return null;
            glass.GetPropertyBlock(block);
            Assert.AreEqual(0.3f, block.GetFloat("_Brightness"), 1e-4f, "HTML: glass da noite");
        }

        [UnityTest]
        public IEnumerator CityOrder_ClosesTheCrate_ThenPutsItOnTheCart()
        {
            yield return LoadScene("E01", PanelsLocation.Yard);
            var home = Part(Crate).transform.position;
            var station = _boot.House.Current.Station("caixote");
            station.Activate();
            yield return null;
            yield return null;
            Assert.IsFalse(Seen(Panels + 0), "os painéis foram para a palha");
            Assert.IsTrue(Seen(Crate + "/Closed/LidNailed"));
            Assert.IsTrue(Seen(Crate + "/Marks/Stamp"));
            Assert.IsFalse(Seen("Stations/Station_Crate/Model/Lid"));
            CollectionAssert.AreEqual(new[] { "Padaria da Lucy", _boot.CrateLabel.Shown[1], "2 painéis · vitral" }, _boot.CrateLabel.Shown);
            StringAssert.StartsWith("Lucy", _boot.CrateLabel.Shown[1], "HTML: NV.nomeCli");
            Assert.AreEqual(home, Part(Crate).transform.position);

            FinishSpeech();
            yield return null;
            station.Activate();
            yield return null;
            yield return null;
            var at = Part(Crate).transform.position - _yard.position;
            Assert.Less(Vector3.Distance(new Vector3(2, 0.95f, 2.37f), at), 0.01f, "HTML: (Rn.x − 0,1; Rn.bed; Rn.z + 0,03)");
            Assert.IsTrue(Seen(Crate + "/Closed"));
        }

        [UnityTest]
        public IEnumerator LetterOrder_LeavesWithTheCart_AndBothAreBackNextDay()
        {
            yield return LoadScene("E03", PanelsLocation.Crate);
            CollectionAssert.AreEqual(new[]
            {
                "Para: Escola para Moças · Brackenford", "De: Oficina de vitrais · Merrowby", _boot.CrateLabel.Shown[2],
            }, _boot.CrateLabel.Shown);
            StringAssert.EndsWith("vidro · frágil", _boot.CrateLabel.Shown[2]);
            _boot.House.Current.Station("caixote").Activate();
            yield return null;
            yield return null;
            Assert.AreEqual(CratePlace.OnCart, _boot.YardOrder.Scene.Crate, "enquanto o Sr. Tobin fala");
            FinishSpeech();
            yield return null;
            yield return null;
            Assert.IsTrue(_boot.Banner.Shown);
            Assert.IsFalse(Seen(Cart), "HTML: NV.depart");
            Assert.IsFalse(Seen(Crate));

            _boot.Banner.Press();
            yield return null;
            _boot.Navigation.Enter(RoomIds.Yard);
            yield return null;
            yield return null;
            Assert.AreEqual(3, _boot.State.Day);
            Assert.IsTrue(Seen(Cart), "HTML: NV.resetCart");
            Assert.IsTrue(Seen("Stations/Station_Crate/Model/Lid"));
        }

        [UnityTest]
        public IEnumerator BathCrate_WaitsClosed_WithABlankLabel()
        {
            yield return LoadScene(null, PanelsLocation.None);
            _boot.State.ActiveBoard = new GalleryBoard { Stage = BoardStage.Crate };
            yield return null;
            yield return null;
            Assert.IsTrue(Seen(Crate + "/Closed/Label"));
            Assert.IsFalse(Seen(Crate + "/Marks"), "HTML: galCaixoteVis só mostra a etiqueta");
            Assert.AreEqual(0, _boot.CrateLabel.Shown.Count);
        }

        [UnityTest]
        public IEnumerator Cargo_HasTheColourOfTheGlassBought_UntilUnloaded()
        {
            yield return LoadScene(null, PanelsLocation.None);
            GlassFlow.Init(_boot.State, _boot.Content);
            _boot.State.Glass.Cargo = new GlassAmounts().Set("az", 0.2).Set("rb", 0.6);
            yield return null;
            yield return null;
            Assert.IsTrue(Seen(Cart + "/Cargo"));
            var block = new MaterialPropertyBlock();
            Part(Cart + "/Cargo/Glass").GetComponent<Renderer>().GetPropertyBlock(block);
            var c = (Color32)block.GetColor("_BaseColor");
            Assert.AreEqual(new Color32(0xa8, 0x23, 0x2e, c.a), c, "HTML: NV.FAMCOR.rb");
            _boot.State.Glass.Cargo = null;
            yield return null;
            yield return null;
            Assert.IsFalse(Seen(Cart + "/Cargo"));
        }
    }
}
