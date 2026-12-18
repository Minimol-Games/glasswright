using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.State;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench.Tools
{
    /// <summary>
    /// E08 · o cartão de ferramenta nova, um por vez (HTML: GWL8 CARTOES, CART_ORD, cartVisto, cartao, cartProx,
    /// SCR.cartao.fim, act e key).
    /// </summary>
    public sealed class ToolCardQueueTests
    {
        [Test]
        public void Catalog_TheHtmlCardsInTheShelfOrder()
        {
            CollectionAssert.AreEqual(new[]
            {
                "referencia", "borda", "pano", "ferro", "espalhar", "chumbo", "bandejas", "sugerir", "panoMacio", "lupa",
                "localizador",
            }, ToolCards.Order);
            Assert.IsNotNull(ToolCards.Get("sugerirForma"));
            Assert.IsNotNull(ToolCards.Get("montesCor"));
            Assert.IsNull(ToolCards.Get("juntar"), "juntar vem no cartão do espalhar");
        }

        [Test]
        public void Catalog_KeysStoreAndDemo()
        {
            var spread = ToolCards.Get("espalhar");
            Assert.AreEqual("E", spread.Key);
            Assert.AreEqual("J", spread.Key2);
            Assert.IsFalse(spread.Store);
            Assert.AreEqual("espalhar", spread.Demo);
            var cloth = ToolCards.Get("pano");
            Assert.IsNull(cloth.Key, "o pano não tem tecla");
            Assert.AreEqual("panoc", cloth.Demo);
            Assert.IsTrue(ToolCards.Get("lupa").Store);
            Assert.AreEqual("L", ToolCards.Get("lupa").Key);
            Assert.AreEqual("Q", ToolCards.Get("referencia").Key);
            Assert.AreEqual("sugerir", ToolCards.Get("sugerirForma").Group, "conta como o sugerir (HTML: de)");
            Assert.AreEqual("lupa", ToolCards.Get("lupa").Group);
        }

        private static (ToolCardQueue q, List<string> done) Queue(GameState s = null)
        {
            var q = new ToolCardQueue(s ?? new GameState());
            return (q, new List<string>());
        }

        [Test]
        public void Request_OpensOnTheNextUpdate()
        {
            var (q, done) = Queue();
            q.Request("borda", () => done.Add("borda"));
            Assert.IsNull(q.Current);
            q.Update(1);
            Assert.AreEqual("borda", q.Current.Id);
            Assert.AreEqual(1, q.OpenedAt);
            CollectionAssert.IsEmpty(done);
        }

        [Test]
        public void Request_UnknownOrSeen_CallsBackAtOnce()
        {
            var s = new GameState();
            s.ToolCardsSeen.Add("sugerir");
            var (q, done) = Queue(s);
            q.Request("juntar", () => done.Add("juntar"));
            q.Request("sugerirForma", () => done.Add("forma"));
            CollectionAssert.AreEqual(new[] { "juntar", "forma" }, done);
            q.Update(0);
            Assert.IsNull(q.Current);
        }

        [Test]
        public void Request_AlreadyQueuedOrOpen_CallsBackAtOnce()
        {
            var (q, done) = Queue();
            q.Request("borda", () => done.Add("1"));
            q.Request("borda", () => done.Add("2"));
            CollectionAssert.AreEqual(new[] { "2" }, done);
            q.Update(0);
            q.Request("borda", () => done.Add("3"));
            CollectionAssert.AreEqual(new[] { "2", "3" }, done);
        }

        [Test]
        public void Confirm_OnlyAfterSixTenths_MarksSeenAndCallsBack()
        {
            var s = new GameState();
            var (q, done) = Queue(s);
            q.Request("sugerirForma", () => done.Add("ok"));
            q.Update(10);
            Assert.IsFalse(q.Confirm(10.6), "HTML: performance.now() - t0 > 600");
            Assert.IsFalse(q.ButtonReady(10.69));
            Assert.IsTrue(q.ButtonReady(10.7), "HTML: a classe espera sai em 700 ms");
            Assert.IsTrue(q.Confirm(10.61));
            CollectionAssert.AreEqual(new[] { "ok" }, done);
            Assert.IsNull(q.Current);
            CollectionAssert.AreEqual(new[] { "sugerir" }, s.ToolCardsSeen, "de.ferrCard[c.de || id]");
            Assert.IsTrue(q.Seen("sugerir"));
        }

        [Test]
        public void Update_OneAtATime_InRequestOrder()
        {
            var (q, done) = Queue();
            q.Request("borda", () => done.Add("borda"));
            q.Request("chumbo", () => done.Add("chumbo"));
            q.Update(0);
            q.Update(1);
            Assert.AreEqual("borda", q.Current.Id);
            q.Confirm(1);
            q.Update(1);
            Assert.AreEqual("chumbo", q.Current.Id);
            Assert.AreEqual(1, q.OpenedAt);
        }

        [Test]
        public void Update_WaitsForTheHandUnderFourSeconds()
        {
            // HTML: cartProx, com o botão apertado na bancada há menos de 4 s, tenta de novo depois.
            var (q, _) = Queue();
            q.Request("borda", () => { });
            q.Update(0, heldFor: 1);
            Assert.IsNull(q.Current);
            q.Update(0, heldFor: 4);
            Assert.AreEqual("borda", q.Current.Id, "segurado há 4 s, abre mesmo assim");
        }

        [Test]
        public void Update_NoLongerValid_SkipsWithTheCallback()
        {
            // HTML: it.vale() falso (o cartão do ferro já no polimento) chama o cb sem abrir.
            var (q, done) = Queue();
            q.Request("ferro", () => done.Add("ferro"), () => false);
            q.Request("borda", () => done.Add("borda"));
            q.Update(0);
            CollectionAssert.AreEqual(new[] { "ferro" }, done);
            Assert.AreEqual("borda", q.Current.Id);
            Assert.IsFalse(q.Seen("ferro"));
        }

        [Test]
        public void Abort_DropsEverythingWithoutCountingOrCallingBack()
        {
            // HTML: aborta, a bancada fechou com o cartão aberto.
            var s = new GameState();
            var (q, done) = Queue(s);
            q.Request("borda", () => done.Add("borda"));
            q.Request("chumbo", () => done.Add("chumbo"));
            q.Update(0);
            q.Abort();
            q.Update(5);
            Assert.IsNull(q.Current);
            CollectionAssert.IsEmpty(done);
            CollectionAssert.IsEmpty(s.ToolCardsSeen);
            Assert.IsTrue(q.Request("borda", () => { }), "volta na próxima vez");
        }

        [Test]
        public void Seen_ByGroup()
        {
            var s = new GameState();
            s.ToolCardsSeen.Add("espalhar");
            var q = new ToolCardQueue(s);
            Assert.IsTrue(q.Seen("espalhar"));
            Assert.IsFalse(q.Seen("borda"));
            Assert.IsFalse(q.Seen("nada"));
            Assert.AreEqual(1, ToolCards.Order.Count(q.Seen));
        }
    }
}
