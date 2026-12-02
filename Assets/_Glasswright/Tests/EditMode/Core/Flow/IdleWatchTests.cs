using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Flow
{
    /// <summary>
    /// B17 · ócio: com nada pendente, a 1ª manhã livre sugere a galeria e, depois, 90 s parado lembram que há o que
    /// fazer (1 por dia, 3 no jogo). HTML: NV.nadaPendente (L24300) e o relógio do ócio (setInterval 1 s, L24406).
    /// </summary>
    public sealed class IdleWatchTests
    {
        private static HtmlContent C => HtmlContent.Instance;

        /// <summary>Manhã da batida 2 (dia livre), E01 e E02 entregues, correio lido, lençóis já tirados.</summary>
        private static GameState Quiet()
        {
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            s.Beat = 2;
            s.Day = 3;
            s.Ftue = 2;
            s.Orders["E01"] = OrderStage.Delivered;
            s.Orders["E02"] = OrderStage.Delivered;
            Assert.IsTrue(GuidanceRules.IsFreeDay(s, C), "pré-condição: batida 2 é dia livre");
            return s;
        }

        private static IdleReminder TickTimes(IdleWatch w, GameState s, int n, bool busy = false)
        {
            var r = IdleReminder.None;
            for (var i = 0; i < n; i++)
            {
                r = w.Tick(s, C, busy);
                if (r != IdleReminder.None) return r;
            }
            return r;
        }

        [Test]
        public void NothingPending_QuietMorning_IsTrue()
        {
            Assert.IsTrue(IdleWatch.NothingPending(Quiet(), C));
        }

        [Test]
        public void NothingPending_NewGame_IsFalse()
        {
            // Dia 1, batida 0, nada entregue: a folha ainda não vira.
            var s = NewGameFactory.Create(C);
            s.Mail.Clear();
            Assert.IsFalse(IdleWatch.NothingPending(s, C));
        }

        [Test]
        public void NothingPending_WithSomethingToDo_IsFalse()
        {
            var mail = Quiet();
            mail.Mail.Add(MailItem.Order("E03"));
            Assert.IsFalse(IdleWatch.NothingPending(mail, C), "carta no correio");

            var order = Quiet();
            order.CurrentOrder = "E03";
            order.Accepted = true;
            order.Orders["E03"] = OrderStage.Accepted;
            Assert.IsFalse(IdleWatch.NothingPending(order, C), "encomenda em produção");

            var cart = Quiet();
            cart.Glass = new GlassState { Cargo = new GlassAmounts().Set("az", 1) };
            Assert.IsFalse(IdleWatch.NothingPending(cart, C), "charrete carregada");

            var board = Quiet();
            board.ActiveBoard = new GalleryBoard { StainedGlass = "V02", Cut = "classico", Size = 108 };
            Assert.IsFalse(IdleWatch.NothingPending(board, C), "prancha da galeria na mesa");
        }

        [Test]
        public void NothingPending_DemoOver_IsFalse()
        {
            var s = Quiet();
            foreach (var e in C.OrderSequence) s.Orders[e] = OrderStage.Delivered;
            s.End = true;
            Assert.IsFalse(IdleWatch.NothingPending(s, C));
        }

        [Test]
        public void Tick_FirstFreeMorning_SuggestsTheGalleryAfterTwoSeconds()
        {
            var s = Quiet();
            var w = new IdleWatch();

            Assert.AreEqual(IdleReminder.None, w.Tick(s, C, false));
            Assert.AreEqual(IdleReminder.FreeMorning, w.Tick(s, C, false));
            Assert.IsTrue(s.IdleFirstShown);
            Assert.AreEqual(3, s.IdleDay);
            Assert.AreEqual(0, w.Seconds);
        }

        [Test]
        public void Tick_AfterTheSuggestion_SameDay_NeverReminds()
        {
            var s = Quiet();
            var w = new IdleWatch();
            TickTimes(w, s, 2);

            Assert.AreEqual(IdleReminder.None, TickTimes(w, s, 200));
        }

        [Test]
        public void Tick_NinetySecondsIdleOnAnotherDay_Reminds()
        {
            var s = Quiet();
            s.IdleFirstShown = true;
            s.IdleDay = 3;
            s.Beat = 3;
            s.Day = 4;
            var w = new IdleWatch();

            Assert.AreEqual(IdleReminder.None, TickTimes(w, s, 89));
            Assert.AreEqual(IdleReminder.NothingPending, w.Tick(s, C, false));
            Assert.AreEqual(1, s.IdleReminders);
            Assert.AreEqual(4, s.IdleDay);
        }

        [Test]
        public void Tick_RemindsAtMostThreeTimesInTheGame()
        {
            var s = Quiet();
            s.IdleFirstShown = true;
            s.IdleReminders = 3;
            s.Beat = 3;
            s.Day = 4;

            Assert.AreEqual(IdleReminder.None, TickTimes(new IdleWatch(), s, 300));
        }

        [Test]
        public void Tick_BusySceneOrSomethingPending_ResetsTheClock()
        {
            var s = Quiet();
            s.IdleFirstShown = true;
            s.Beat = 3;
            s.Day = 4;
            var w = new IdleWatch();

            TickTimes(w, s, 60);
            w.Tick(s, C, true);
            Assert.AreEqual(0, w.Seconds, "cena ocupada");

            TickTimes(w, s, 60);
            s.Mail.Add(MailItem.Order("E03"));
            w.Tick(s, C, false);
            Assert.AreEqual(0, w.Seconds, "algo pendente");
        }

        [Test]
        public void Tick_SheetsStillCoveringBeforeTheTutorialEnds_ResetsTheClock()
        {
            var s = Quiet();
            s.Ftue = 1;
            s.Sheets["mesa"] = 1;
            var w = new IdleWatch();

            Assert.AreEqual(IdleReminder.None, TickTimes(w, s, 200));
            Assert.AreEqual(0, w.Seconds);
        }
    }
}
