using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Localization.Tables;

namespace Glasswright.Editor.Tests
{
    /// <summary>
    /// A01 · nenhum texto fica em português no inglês: o HTML deixa alguns sem GWt, e o porte os traduz (CONVENCOES §13).
    /// Nome próprio e palavra igual nas duas línguas entram na lista.
    /// </summary>
    public sealed class LocalizationTablesTests
    {
        private const string Folder = "Assets/_Glasswright/Localization/Tables/";

        private static readonly HashSet<string> SameInBoth = new()
        {
            "carta.ada.assina", "order.E08.assinatura", "letter.hale.assina", "letter.pembroke.assina", "letter.lucy.assina", "letter.bath.assina",
            "thanks.E01.assina", "thanks.E03.assina", "thanks.E05.assina", "thanks.E06.assina",
            "postmark.merrowby", "postmark.E03", "postmark.E06", "postmark.E09", "postmark.adaCarta", "postmark.ada",
            "plan.E03.place", "plan.E06.place", "plan.E09.place", "disco.farol",
            "bench.cut.name.radial", "order.E03.city", "order.E06.city", "order.E09.city",
            "client.C01.name", "client.C03.name", "client.C04.name", "client.C05.name", "client.C06.name", "client.C07.name",
            "glyph.a.keyboard", "glyph.b.keyboard", "glyph.tab.keyboard", "glyph.del.keyboard", "glyph.gallery.pad",
            "map.name.forn", "map.label.title", "map.label.glassco", "notebook.ada", "order.E06.addressee", "glassco.title", "glassco.signature",
            "tools.inviteName", "boards.cut.radial", "gazette.town", "gazette.story2.kicker", "gazette.story5.kicker",
            "ending.postcardHeader", "ending.postcardSignature", "ending.postmark",
            "options.mesa.encaixe.normal", "options.acesso.tempo_gestos.normal", "options.acesso.espaco.normal", "options.acesso.cursor.normal",
            "options.acesso.idioma.pt-BR", "options.acesso.idioma.en", "options.acesso.idioma.es",
            "options.acesso.daltonismo.protan", "options.acesso.daltonismo.deutan", "options.acesso.daltonismo.tritan",
            "crate.label.to.E06", "gallery.folder.label", "gallery.folder.label.place", "day.town",
        };

        private static StringTable Table(string name, string locale)
        {
            var table = AssetDatabase.LoadAssetAtPath<StringTable>($"{Folder}{name}_{locale}.asset");
            Assert.IsNotNull(table, $"{name}_{locale}");
            return table;
        }

        private static bool HasWord(string text)
        {
            var run = 0;
            foreach (var c in text)
            {
                run = char.IsLetter(c) ? run + 1 : 0;
                if (run == 3) return true;
            }
            return false;
        }

        [Test]
        public void English_KeepsNoPortugueseText([Values("UI", "Letters")] string name)
        {
            var english = Table(name, "en");
            var left = Table(name, "pt-BR").Values
                .Where(e => HasWord(e.Value) && english.GetEntry(e.KeyId)?.Value == e.Value && !SameInBoth.Contains(e.Key))
                .Select(e => $"{e.Key}: {e.Value}").ToArray();
            Assert.IsEmpty(left, string.Join("\n", left));
        }

        [Test]
        public void EveryText_ExistsInTheThreeLanguages([Values("UI", "Letters")] string name, [Values("en", "es")] string locale)
        {
            var other = Table(name, locale);
            var missing = Table(name, "pt-BR").Values
                .Where(e => !string.IsNullOrEmpty(e.Value) && string.IsNullOrEmpty(other.GetEntry(e.KeyId)?.Value))
                .Select(e => e.Key).ToArray();
            Assert.IsEmpty(missing, string.Join("\n", missing));
        }

        [TestCase("map.tag.delivered", "entregado")]
        [TestCase("map.tag.install", "instalación")]
        [TestCase("map.label.scale", "400 yardas")]
        [TestCase("map.label.pier", "el espigón")]
        public void Spanish_TranslatesWhatTheHtmlLeavesInPortuguese(string key, string text) =>
            Assert.AreEqual(text, Table("UI", "es").GetEntry(key).Value);
    }
}
