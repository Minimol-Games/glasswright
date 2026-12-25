using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Tests.Support;
using Glasswright.Editor.Data;
using Glasswright.Framework.Content;
using NUnit.Framework;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Glasswright.Editor.Tests
{
    /// <summary>
    /// B04 · importador do conteúdo do jogo para o <see cref="GameContentAsset"/>: o asset responde a todo o
    /// <see cref="IGameContent"/> como o conteúdo lido direto dos dados do HTML nos testes (HtmlContent).
    /// </summary>
    public sealed class GameContentImporterTests
    {
        private GameContentAsset _asset;
        private static IGameContent Html => HtmlContent.Instance;

        [OneTimeSetUp]
        public void Build() => _asset = GameContentImporter.Build();

        [OneTimeTearDown]
        public void Destroy() => Object.DestroyImmediate(_asset);

        [Test]
        public void Lists_SequenceTitlesAndAgenda_MatchTheHtml()
        {
            CollectionAssert.AreEqual(Html.OrderSequence, _asset.OrderSequence);
            CollectionAssert.AreEqual(Html.TitleThresholds, _asset.TitleThresholds);
            CollectionAssert.AreEqual(Html.Agenda.Select(b => (b.Type, b.OrderId, b.Skip)),
                _asset.Agenda.Select(b => (b.Type, b.OrderId, b.Skip)));
            CollectionAssert.AreEquivalent(Html.FamilyPrices, _asset.FamilyPrices);
        }

        [Test]
        public void Orders_EveryOrderAnswersLikeTheHtml()
        {
            foreach (var id in HtmlData.Orders.Properties().Select(p => p.Name))
            {
                Assert.AreEqual(Html.IsCityOrder(id), _asset.IsCityOrder(id), id);
                var (h, a) = (Html.Terms(id), _asset.Terms(id));
                Assert.AreEqual((h.LetterCoins, h.Level, h.DirtySheets, h.PartialPercent),
                    (a.LetterCoins, a.Level, a.DirtySheets, a.PartialPercent), id);
                Assert.AreEqual(Html.PrestigeReward(id), _asset.PrestigeReward(id), id);
                Assert.AreEqual(Html.Cut(id), _asset.Cut(id), id);
                Assert.AreEqual(Html.NominalSize(id), _asset.NominalSize(id), id);
                Assert.AreEqual(Html.CardPieces(id), _asset.CardPieces(id), id);
                Assert.AreEqual(Html.OrderStainedGlass(id), _asset.OrderStainedGlass(id), id);
                Assert.AreEqual(Html.OrderRoom(id), _asset.OrderRoom(id), id);
                var (hn, an) = (Html.GlassNeed(id), _asset.GlassNeed(id));
                CollectionAssert.AreEqual(hn.Families, an.Families, id);
                foreach (var f in hn.Families) Assert.AreEqual(hn.Get(f), an.Get(f), $"{id} {f}");
            }
        }

        [Test]
        public void Options_EveryDefinitionMatchesTheHtml()
        {
            Assert.AreEqual(Html.Options.Count, _asset.Options.Count);
            for (var i = 0; i < Html.Options.Count; i++)
            {
                var (h, a) = (Html.Options[i], _asset.Options[i]);
                Assert.AreEqual(h.Id, a.Id);
                CollectionAssert.AreEqual(h.Values, a.Values, h.Id);
                Assert.AreEqual(h.Scope, a.Scope, h.Id);
                CollectionAssert.AreEquivalent(h.PresetValues, a.PresetValues, h.Id);
                CollectionAssert.AreEquivalent(h.TableValues, a.TableValues, h.Id);
            }
        }

        [Test]
        public void StainedGlass_GallerySplitsAndPieceCounts_MatchTheHtml()
        {
            foreach (var id in HtmlData.Windows.Properties().Select(p => p.Name).Append("X99"))
            {
                Assert.AreEqual(Html.HasStainedGlass(id), _asset.HasStainedGlass(id), id);
                if (Html.HasStainedGlass(id)) Assert.AreEqual(Html.StainedGlassShape(id), _asset.StainedGlassShape(id), id);
                var (h, a) = (Html.GallerySplit(id), _asset.GallerySplit(id));
                Assert.AreEqual(h == null, a == null, id);
                if (h == null) continue;
                CollectionAssert.AreEqual(h.Families, a.Families, id);
                foreach (var f in h.Families) Assert.AreEqual(h.Get(f), a.Get(f), $"{id} {f}");
            }
            foreach (var c in Golden.Cases("pieces", "pieces"))
            {
                var (g, cut, size, scale) = (c.Args[0].Value<string>(), c.Args[1].Value<string>(),
                    c.Args[2].Value<int>(), c.Args[3].Value<string>());
                Assert.AreEqual(Html.PieceCount(g, cut, size, scale), _asset.PieceCount(g, cut, size, scale),
                    $"{g}|{cut}|{size}|{scale}");
            }
        }

        [Test]
        public void ShopItems_RecordsAndTools_MatchTheHtml()
        {
            CollectionAssert.AreEqual(Html.Records, _asset.Records);
            foreach (var d in HtmlData.House["DISCOS"]!)
            {
                var id = d.Value<string>("id");
                Assert.AreEqual(Html.RecordForSale(id), _asset.RecordForSale(id), id);
                Assert.AreEqual(Html.RecordPrice(id), _asset.RecordPrice(id), id);
            }
            foreach (var t in HtmlData.Load("pt-BR/glassco.json")["tools"]!.Append(JObject.Parse("{\"id\":\"nenhuma\"}")))
            {
                var id = t.Value<string>("id");
                Assert.AreEqual(Html.ToolPrice(id), _asset.ToolPrice(id), id);
            }
        }
    
        [Test]
        public void Asset_InTheProject_IsUpToDateWithTheData()
        {
            var saved = UnityEditor.AssetDatabase.LoadAssetAtPath<GameContentAsset>(GameContentImporter.AssetPath);
            Assert.IsNotNull(saved, "importe pelo menu Glasswright ▸ Data ▸ Import Game Content");
            _asset.name = saved.name;
            Assert.AreEqual(UnityEditor.EditorJsonUtility.ToJson(_asset), UnityEditor.EditorJsonUtility.ToJson(saved),
                "o asset está velho: importe de novo");
        }
    }
}
