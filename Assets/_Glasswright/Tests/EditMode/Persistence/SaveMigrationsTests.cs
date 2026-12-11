using System.Text;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Persistence.Tests
{
    /// <summary>
    /// A11 · as migrações do save. v1 → v2 (D09): as etapas "A casa faz" (<c>AutoStages</c>) viram as opções
    /// <c>oficio.*</c> do jogo, que o <see cref="CraftFlow.IsAuto"/> passa a ler (HTML: NV.auto → f.opcao).
    /// </summary>
    public sealed class SaveMigrationsTests
    {
        private static GameState Load(string state) =>
            SaveSerializer.Default.Deserialize(Encoding.UTF8.GetBytes("{\"saveVersion\":1,\"state\":" + state + "}"));

        [Test]
        public void V1ToV2_AutoStages_BecomeCraftOptions()
        {
            var s = Load("{\"Day\":3,\"AutoStages\":[\"Measure\",\"Cleaning\",\"Install\",\"Cut\",\"Crate\"]}");

            Assert.AreEqual(3, s.Day);
            Assert.AreEqual("automatica", s.Options["oficio.medicao"]);
            Assert.AreEqual("pular", s.Options["oficio.limpeza"]);
            Assert.AreEqual("pular", s.Options["oficio.instalacao"]);
            Assert.AreEqual("automatica", s.Options["oficio.corte"]);
            Assert.IsFalse(s.Options.ContainsKey("oficio.caixote"), "o caixote é sempre da casa, sem opção");
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Measure));
            Assert.IsTrue(CraftFlow.IsAuto(s, CraftStage.Cleaning));
            Assert.IsFalse(CraftFlow.IsAuto(s, CraftStage.Visit));
        }

        [Test]
        public void V1ToV2_StageOfTheWorkshopStyle_MarksCustom()
        {
            // Visita, medição, limpeza e instalação contam para o "Personalizado" (I5); corte, cavalete e massa não.
            Assert.IsTrue(Load("{\"AutoStages\":[\"Visit\"]}").CustomPreset);
            Assert.IsFalse(Load("{\"AutoStages\":[\"Cut\",\"Easel\",\"Putty\"]}").CustomPreset);
            Assert.IsFalse(Load("{}").CustomPreset);
        }

        [Test]
        public void V1ToV2_OldSave_StartsInTheWorkshopOnTheNormalTable()
        {
            var s = Load("{\"Day\":2}");

            Assert.AreEqual(PlayStyle.Workshop, s.PlayStyle);
            Assert.AreEqual(TableLevel.Normal, s.TableLevel);
        }
    }
}
