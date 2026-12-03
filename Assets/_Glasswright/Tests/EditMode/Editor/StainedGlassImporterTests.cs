using System.IO;
using System.Linq;
using Glasswright.Core.Tests.Support;
using Glasswright.Editor.Data;
using Glasswright.Framework.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Glasswright.Editor.Tests
{
    /// <summary>D13 · importador dos desenhos de vitral para o catálogo (ScriptableObject).</summary>
    public sealed class StainedGlassImporterTests
    {
        [Test]
        public void Parse_WindowsJson_MatchesTheCoreLoaderForEveryWindow()
        {
            var data = StainedGlassImporter.Parse(File.ReadAllText(StainedGlassImporter.JsonPath));
            CollectionAssert.AreEqual(HtmlWindows.Ids.ToArray(), data.Select(d => d.Id).ToArray());
            foreach (var d in data)
            {
                var actual = d.ToStainedGlass();
                var expected = HtmlWindows.Get(d.Id);
                Assert.AreEqual(expected.Shape, actual.Shape, d.Id);
                Assert.AreEqual(expected.Width, actual.Width, d.Id);
                Assert.AreEqual(expected.Height, actual.Height, d.Id);
                Assert.AreEqual(expected.LeadWidth, actual.LeadWidth, d.Id);
                Assert.AreEqual(expected.OnePiecePerRegion, actual.OnePiecePerRegion, d.Id);
                CollectionAssert.AreEqual(expected.Silhouette, actual.Silhouette, d.Id);
                Assert.AreEqual(expected.Regions.Count, actual.Regions.Count, d.Id);
                for (var i = 0; i < expected.Regions.Count; i++)
                {
                    CollectionAssert.AreEqual(expected.Regions[i].Points, actual.Regions[i].Points, $"{d.Id} {i}");
                    Assert.AreEqual(expected.Regions[i].Color, actual.Regions[i].Color);
                    Assert.AreEqual(expected.Regions[i].Glass, actual.Regions[i].Glass);
                    Assert.AreEqual(expected.Regions[i].Tag, actual.Regions[i].Tag);
                }
                Assert.AreEqual(expected.Paint.Count, actual.Paint.Count, d.Id);
                for (var i = 0; i < expected.Paint.Count; i++)
                {
                    Assert.AreEqual(expected.Paint[i].Width, actual.Paint[i].Width);
                    CollectionAssert.AreEqual(expected.Paint[i].Points, actual.Paint[i].Points);
                }
            }
        }

        [Test]
        public void Catalog_ImportedAsset_IsUpToDateWithTheJson()
        {
            // O asset commitado tem de ser o que o importador gera hoje (importar de novo não muda nada).
            var catalog = AssetDatabase.LoadAssetAtPath<StainedGlassCatalog>(StainedGlassImporter.AssetPath);
            Assert.IsNotNull(catalog, "rode Glasswright ▸ Data ▸ Import Stained Glass");
            var fresh = ScriptableObject.CreateInstance<StainedGlassCatalog>();
            fresh.name = catalog.name;
            try
            {
                fresh.Replace(StainedGlassImporter.Parse(File.ReadAllText(StainedGlassImporter.JsonPath)));
                Assert.AreEqual(EditorJsonUtility.ToJson(fresh), EditorJsonUtility.ToJson(catalog));
            }
            finally
            {
                Object.DestroyImmediate(fresh);
            }
        }
    }
}
