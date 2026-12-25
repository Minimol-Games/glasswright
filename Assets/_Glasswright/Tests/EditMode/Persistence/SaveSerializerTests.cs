using System;
using System.Collections.Generic;
using System.Text;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using Glasswright.Persistence.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Persistence.Tests
{
    /// <summary>A11 · o save guarda todo o estado (R5), versionado, com migrações em ordem.</summary>
    public sealed class SaveSerializerTests
    {
        private static GameState RoundTrip(GameState s) => SaveSerializer.Default.Deserialize(SaveSerializer.Default.Serialize(s));

        [Test]
        public void RoundTrip_EveryPropertyFilled_KeepsTheWholeState()
        {
            var filled = StateFiller.Filled();
            var expected = StateDump.Of(filled);

            // O preenchedor tem de mudar todas as propriedades; senão o teste não prova nada para elas.
            var empty = (JObject)StateDump.Of(new GameState());
            foreach (var p in (JObject)expected)
                Assert.IsFalse(JToken.DeepEquals(p.Value, empty[p.Key]), "StateFiller não mudou " + p.Key);

            Assert.AreEqual(expected.ToString(), StateDump.Of(RoundTrip(filled)).ToString());
        }

        [Test]
        public void RoundTrip_EveryStepOfTheDemo_KeepsTheStateAndEndsWith595()
        {
            var steps = 0;
            var s = ScriptedPlayer.PlayDemo(HtmlContent.Instance, new StringBuilder(), state =>
            {
                steps++;
                var reloaded = RoundTrip(state);
                Assert.AreEqual(StateDump.Of(state).ToString(), StateDump.Of(reloaded).ToString(), "passo " + steps);
                return reloaded;
            });

            Assert.Greater(steps, 50);
            Assert.AreEqual(10, s.Day);
            Assert.AreEqual(595, s.Coins);
        }

        [Test]
        public void Deserialize_SaveFromBeforeTheGramophone_PlaysTheHouseRecord()
        {
            var json = JObject.Parse(Encoding.UTF8.GetString(SaveSerializer.Default.Serialize(new GameState { RecordOnPlatter = "sala", RecordPlaying = false })));
            var state = (JObject)json["state"]!;
            Assert.IsTrue(state.Remove("RecordOnPlatter") && state.Remove("RecordPlaying"));
            var loaded = SaveSerializer.Default.Deserialize(Encoding.UTF8.GetBytes(json.ToString()));
            Assert.AreEqual("oficina", loaded.RecordOnPlatter);
            Assert.IsTrue(loaded.RecordPlaying);
        }

        [Test]
        public void Serialize_Always_WritesTheCurrentSaveVersion()
        {
            var json = JObject.Parse(Encoding.UTF8.GetString(SaveSerializer.Default.Serialize(new GameState())));

            Assert.AreEqual(SaveMigrations.CurrentVersion, json["saveVersion"]!.Value<int>());
            Assert.IsInstanceOf<JObject>(json["state"]);
        }

        [Test]
        public void Serialize_Enums_AreWrittenByName()
        {
            var s = new GameState { Panels = PanelsLocation.Crate };
            s.Orders["E01"] = OrderStage.Measured;

            var state = JObject.Parse(Encoding.UTF8.GetString(SaveSerializer.Default.Serialize(s)))["state"]!;

            Assert.AreEqual("Crate", state["Panels"]!.Value<string>());
            Assert.AreEqual("Measured", state["Orders"]!["E01"]!.Value<string>());
        }

        [Test]
        public void Deserialize_NewerVersion_Throws()
        {
            var data = Encoding.UTF8.GetBytes("{\"saveVersion\":" + (SaveMigrations.CurrentVersion + 1) + ",\"state\":{}}");

            Assert.Throws<SaveFormatException>(() => SaveSerializer.Default.Deserialize(data));
        }

        [Test]
        public void Deserialize_WithoutVersion_Throws()
        {
            Assert.Throws<SaveFormatException>(() => SaveSerializer.Default.Deserialize(Encoding.UTF8.GetBytes("{\"state\":{}}")));
        }

        [Test]
        public void Deserialize_NotJson_Throws()
        {
            Assert.Throws<SaveFormatException>(() => SaveSerializer.Default.Deserialize(Encoding.UTF8.GetBytes("lata vazia")));
        }

        [Test]
        public void Deserialize_OlderVersion_AppliesEachMigrationInOrder()
        {
            var applied = new List<int>();
            var migrations = new Dictionary<int, Action<JObject>>
            {
                [1] = state => { applied.Add(1); state["Coins"] = state["Xelins"]; state.Remove("Xelins"); },
                [2] = state => { applied.Add(2); state["Coins"] = state["Coins"]!.Value<int>() + 5; },
            };
            var serializer = new SaveSerializer(3, migrations);

            var s = serializer.Deserialize(Encoding.UTF8.GetBytes("{\"saveVersion\":1,\"state\":{\"Xelins\":40}}"));

            CollectionAssert.AreEqual(new[] { 1, 2 }, applied);
            Assert.AreEqual(45, s.Coins);
        }

        [Test]
        public void Constructor_MissingMigrationStep_Throws()
        {
            Assert.Throws<ArgumentException>(() => new SaveSerializer(3, new Dictionary<int, Action<JObject>> { [2] = _ => { } }));
        }
    }
}
