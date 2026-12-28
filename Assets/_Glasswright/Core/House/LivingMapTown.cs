using Glasswright.Core.Glass;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>C12 · o que o mapa vivo mostra do estado do jogo: a charrete e o trem (HTML: GWmv.info).</summary>
    public readonly struct LivingMapTown
    {
        public LivingMapTown(bool glassOrdered, bool cartAtDoor, bool mailComing)
        {
            GlassOrdered = glassOrdered;
            CartAtDoor = cartAtDoor;
            MailComing = mailComing;
        }

        /// <summary>Vidro pago, a caminho: a carroça passa carregada (HTML: pedido).</summary>
        public bool GlassOrdered { get; }

        /// <summary>A charrete espera a descarga à porta da oficina (HTML: carga).</summary>
        public bool CartAtDoor { get; }

        /// <summary>Há correio para chegar: carta, ferramenta, disco, pagamento ou agradecimento (HTML: correio).</summary>
        public bool MailComing { get; }

        public static LivingMapTown Of(GameState s)
        {
            var cargo = Any(s.Glass?.Cargo);
            return new LivingMapTown(!cargo && Any(s.Glass?.Ordered), cargo,
                s.Mail.Count > 0 || s.Package.Count > 0 || s.OrderedRecords.Exists(r => !r.Mailed) ||
                s.Pending.Exists(p => !p.Mailed) || s.ThanksQueue.Exists(t => !t.Mailed));
        }

        private static bool Any(GlassAmounts glass)
        {
            if (glass == null) return false;
            foreach (var family in glass.Families)
                if (glass.Get(family) > 0) return true;
            return false;
        }
    }
}
