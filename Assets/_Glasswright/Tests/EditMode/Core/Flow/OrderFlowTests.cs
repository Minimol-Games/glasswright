using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B05 · o pagamento da entrega segue a opção da limpeza: com a casa limpando as peças (oficio.limpeza "pular"),
    /// as folhas sujas não entram (HTML: bancada f.pagamento, s = 0 com "pular").
    /// </summary>
    public sealed class OrderFlowTests
    {
        private static readonly HtmlContent C = HtmlContent.Instance;

        [TestCase(false, 15)]
        [TestCase(true, 0)]
        public void Deliver_E02WithThreeDirtySheets_PaysDirtyOnlyWhenPlayed(bool houseCleans, int expectedDirty)
        {
            var s = NewGameFactory.Create(C);
            if (houseCleans) OptionsFlow.SetOption(s, C, "oficio.limpeza", "pular");
            OrderFlow.Accept(s, C, "E02", () => .5);

            var payment = OrderFlow.Deliver(s, C, "E02");

            Assert.AreEqual(expectedDirty, payment.Dirty);
        }
    }
}
