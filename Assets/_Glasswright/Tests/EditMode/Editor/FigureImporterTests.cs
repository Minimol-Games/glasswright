using System.IO;
using System.Linq;
using Glasswright.Core.Tests.Support;
using Glasswright.Editor.Data;
using Glasswright.Framework.Content;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Glasswright.Editor.Tests
{
    /// <summary>D04 · importador das figuras das peças figurativas para o catálogo (ScriptableObject).</summary>
    public sealed class FigureImporterTests
    {
        [Test]
        public void Parse_FiguresJson_GivesTheSameSetAsTheCoreLoader()
        {
            var json = File.ReadAllText(FigureImporter.JsonPath);
            var (shapes, windows) = FigureImporter.Parse(json);
            var catalog = ScriptableObject.CreateInstance<FigureCatalog>();
            try
            {
                catalog.Replace(shapes, windows);
                var actual = catalog.Set;
                var expected = HtmlFigures.Set;
                var root = JObject.Parse(json);
                var names = ((JObject)root["shapes"]!).Properties().Select(p => p.Name).ToList();
                CollectionAssert.AreEqual(names, shapes.Select(s => s.Name).ToArray());
                foreach (var name in names)
                    CollectionAssert.AreEqual(expected.Shape(name), actual.Shape(name), name);
                foreach (var id in ((JObject)root["byWindow"]!).Properties().Select(p => p.Name).Append("B01"))
                    CollectionAssert.AreEqual(expected.ForWindow(id), actual.ForWindow(id), id);
                Assert.IsNull(actual.Shape("nenhuma"));
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }
    }
}
