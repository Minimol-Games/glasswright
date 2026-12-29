using System.Collections;
using System.Linq;
using Glasswright.App.House;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Glasswright.PlayMode.Tests.House
{
    /// <summary>
    /// C02, C13 · a mesa de montagem com o cartão do vitral em curso, os painéis prontos, as peças já no lugar em cores e
    /// as pranchas atrás da pasta da galeria. HTML: r.buildCart, NV.cartProgress, me.sync e me.GWpanels.
    /// </summary>
    public sealed class HouseWorkshopTableTests : InputTestFixture
    {
        private const string ScenePath = "Assets/_Glasswright/Scenes/House.unity";
        private const string Table = "Stations/Station_Bench/Model/Dressing/";
        private const string Cartoon = Table + "Prop_Cartoon/";
        private const string Board = "Stations/Station_BoardRack/Model/Boards/Board_";

        private HouseBootstrap _boot;
        private Transform _room;

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
        }

        private IEnumerator LoadScene(string order = null, string locale = "pt-BR")
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
            yield return LocalizationSettings.InitializationOperation;
            LocalizationSettings.SelectedLocale = LocalizationSettings.AvailableLocales.GetLocale(locale);
            _boot = Object.FindAnyObjectByType<HouseBootstrap>();
            var s = _boot.State;
            s.Sheets.Clear();
            s.GlassMode = GlassMode.Off;
            s.Day = 2;
            if (order != null)
            {
                s.CurrentOrder = order;
                s.Accepted = s.Measured = true;
                s.Orders[order] = OrderStage.Accepted;
            }
            _boot.Navigation.Enter(RoomIds.Workshop);
            _room = _boot.House.Current.transform;
            yield return Settle();
        }

        private static IEnumerator Settle()
        {
            yield return null;
            yield return null;
        }

        private Transform Part(string path)
        {
            var part = _room.Find(path);
            Assert.IsNotNull(part, path);
            return part;
        }

        private bool Seen(string path) => Part(path).gameObject.activeInHierarchy;

        [UnityTest]
        public IEnumerator Cartoon_LiesOnTheTable_InTheRealSize_WithTheWidthTowardsTheCamera()
        {
            yield return LoadScene("E01");
            var page = _boot.Cartoon.Page;
            var size = Part(Cartoon + "Sheet").GetComponent<Renderer>().bounds;
            Assert.AreEqual(page.Meters.y + 0.14f, size.size.x, 2e-3, "a altura do vitral vai ao longo da mesa");
            Assert.AreEqual(page.Meters.x + 0.14f, size.size.z, 2e-3);
            Assert.AreEqual(-0.5f, size.center.x - _room.position.x, 2e-3, "no meio da mesa");
            Assert.AreEqual(-1.9f, size.center.z - _room.position.z, 2e-3);
            var top = _room.Find("Stations/Station_Bench/Model").Cast<Transform>().Where(t => t.name.StartsWith("Prop_Table"))
                .SelectMany(t => t.GetComponentsInChildren<Renderer>()).Max(r => r.bounds.max.y);
            Assert.AreEqual(top + 0.002f, size.center.y, 1e-3, "sobre o tampo, sem afundar nele");
            Assert.IsNotNull(page.Sketch);
            Assert.IsNotNull(_boot.Cartoon.Texture);
            StringAssert.StartsWith("cartão 1:1 · ", _boot.Cartoon.Caption);
            StringAssert.EndsWith("2 painéis", _boot.Cartoon.Caption);
            StringAssert.Contains("1,70 m", _boot.WindowScale.Shown);
            for (var i = 0; i < 3; i++) Assert.IsFalse(Seen(Cartoon + "Panel_" + i));
            for (var i = 0; i < 3; i++) Assert.IsFalse(Seen(Board + i));
        }

        [UnityTest]
        public IEnumerator Papers_FollowTheLanguage_AndTheMissingMeasure()
        {
            yield return LoadScene("E01", "en");
            _boot.State.CurrentKind = OrderKind.City;
            _boot.State.Measured = false;
            yield return Settle();
            StringAssert.StartsWith("1:1 cartoon · ? × ? · ", _boot.Cartoon.Caption);
            StringAssert.StartsWith("? × ?|← 1.70 m|", _boot.WindowScale.Shown);
        }

        [UnityTest]
        public IEnumerator BuiltOrder_HasItsPanelsOnTheCartoon_UntilTheyGoToTheYard()
        {
            yield return LoadScene("E01");
            _boot.State.Panels = PanelsLocation.Table;
            yield return Settle();
            Assert.IsTrue(Seen(Cartoon + "Panel_0"));
            Assert.IsTrue(Seen(Cartoon + "Panel_1"));
            Assert.IsFalse(Seen(Cartoon + "Panel_2"), "o vitral da Lucy tem dois painéis");
            var panel = Part(Cartoon + "Panel_1").GetComponentInChildren<Renderer>();
            Assert.AreEqual(Vector3.up, Round(-panel.transform.forward), "deitado, virado para cima");
            var block = new MaterialPropertyBlock();
            panel.GetPropertyBlock(block);
            Assert.IsNotNull(block.GetTexture("_MainTex"), "a arte do vitral");
            foreach (var c in panel.transform.parent.GetComponentsInChildren<Collider>()) Assert.IsFalse(c.enabled, "o clique é da mesa");

            _boot.State.Panels = PanelsLocation.Yard;
            yield return Settle();
            Assert.IsFalse(Seen(Cartoon + "Panel_0"));
        }

        [UnityTest]
        public IEnumerator BenchLeftHalfway_ColorsThePlacedPieces()
        {
            yield return LoadScene("E01");
            Assert.IsEmpty(_boot.Cartoon.Page.Placed);
            _boot.OpenBench();
            for (var i = 0; i < 600 && !_boot.BenchOpen; i++) yield return null;
            Assert.IsTrue(_boot.BenchOpen, "a bancada abriu");
            yield return Settle();
            _boot.CloseBench();
            for (var i = 0; i < 5; i++) yield return null;
            var saved = _boot.State.BenchOrders["E01"].Table;
            Assert.IsNotNull(saved, "a mesa ficou guardada");
            var before = saved.Pieces.Count(p => p.Placed);
            Assert.AreEqual(before, _boot.Cartoon.Page.Placed.Count);

            var more = new BenchTableSave();
            more.Pieces.AddRange(saved.Pieces);
            foreach (var p in more.Pieces.Where(p => !p.Placed).Take(5)) p.Placed = true;
            _boot.State.BenchOrders["E01"].Table = more;
            yield return Settle();
            Assert.AreEqual(before + 5, _boot.Cartoon.Page.Placed.Count, "o mesmo corte da bancada");
            Assert.IsNotNull(_boot.Cartoon.Page.Color);
        }

        [UnityTest]
        public IEnumerator Boards_StandBehindTheFolder_OnePerSavedBoard()
        {
            yield return LoadScene();
            _boot.State.BoardRack.Add(new GalleryBoard { StainedGlass = "V07" });
            _boot.State.ActiveBoard = new GalleryBoard { StainedGlass = "V04", Stage = BoardStage.Built };
            yield return Settle();
            Assert.IsTrue(Seen(Board + 0));
            Assert.IsTrue(Seen(Board + 1));
            Assert.IsFalse(Seen(Board + 2));
            Assert.IsTrue(Seen(Cartoon + "Panel_0"), "a prancha montada está na mesa");
            Assert.AreEqual(630, _boot.Cartoon.Page.Meters.x * 1000, 1, "o cartão é o da prancha");
        }

        private static Vector3 Round(Vector3 v) => new Vector3(Mathf.Round(v.x), Mathf.Round(v.y), Mathf.Round(v.z));
    }
}
