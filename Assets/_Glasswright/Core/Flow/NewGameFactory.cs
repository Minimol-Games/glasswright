using Glasswright.Core.Content;
using Glasswright.Core.Options;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>O estado de um jogo novo. HTML: NV.load (jogo novo) + NV.vidInit + f.novoJogo.</summary>
    public static class NewGameFactory
    {
        /// <summary>Estações cobertas por lençol no começo. HTML: NV.load → de.sheets.</summary>
        public static readonly string[] CoveredStations = { "vit", "quadro", "mem", "mesa", "cav" };

        public static GameState Create(IGameContent c)
        {
            var s = new GameState { Day = 1, Beat = 0, Coins = 0 };

            // A chegada: a carta da Ada no correio e os móveis cobertos.
            s.Mail.Add(new MailItem { Kind = MailKind.Ada });
            foreach (var station in CoveredStations) s.Sheets[station] = 1;

            // A bancada já conhece as encomendas da demo, com o tamanho nominal.
            foreach (var orderId in c.OrderSequence)
                s.BenchOrders[orderId] = new BenchOrderRecord { Size = c.NominalSize(orderId) };

            GlassFlow.Init(s, c);
            RecordsFlow.Init(s);
            OptionsFlow.Init(s, c);
            return s;
        }
    }
}
