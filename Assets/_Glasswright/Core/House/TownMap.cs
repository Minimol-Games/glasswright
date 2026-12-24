using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C12 · as regras do mapa de Merrowby: os alfinetes dos clientes da cidade, o que o clique em cada um faz e onde a
    /// lupa abre. HTML: ln("mapa") refreshPins (t = l.id === de.cur &amp;&amp; Ch()), os rt de E01/E02/E05, "forn" e
    /// "casa", NV.fornGuard e o enter.
    /// </summary>
    public static class TownMap
    {
        /// <summary>O alfinete da oficina (HTML: Sf "casa").</summary>
        public const string Home = "casa";

        /// <summary>O alfinete da Merrowby Glass Co. (HTML: Sf "forn").</summary>
        public const string GlassCo = "forn";

        /// <summary>O alfinete do cliente aparece depois da carta aceita (HTML: !!de.o[id] &amp;&amp; de.o[id] !== "carta").</summary>
        public static bool ClientPinShown(GameState s, string orderId) =>
            s.Orders[orderId] != OrderStage.NotArrived && s.Orders[orderId] != OrderStage.Letter;

        /// <summary>O alfinete acende quando há o que fazer lá (HTML: l.id === de.cur &amp;&amp; Ch()).</summary>
        public static bool ClientPinLit(GameState s, string orderId) =>
            orderId == s.CurrentOrder && StationBlocks.NeedsTheTown(s);

        /// <summary>O que o clique no alfinete do cliente faz (HTML: tap dos rt E01/E02/E05).</summary>
        public static MapTap TapClient(GameState s, string orderId)
        {
            if (s.Orders[orderId] == OrderStage.Delivered || (orderId == s.CurrentOrder && s.Installed)) return MapTap.Memories;
            if (orderId != s.CurrentOrder) return MapTap.NothingHere;
            if (s.Measured && s.Panels != PanelsLocation.Cart) return MapTap.BuildFirst;
            return s.Measured ? MapTap.Install : MapTap.Visit;
        }

        /// <summary>
        /// Carta guardada por falta de vidro e nada pendente na cidade: a Glass Co. é a prioridade (HTML: NV.fornGuard).
        /// </summary>
        public static bool GlassCoFirst(GameState s, IGameContent c) =>
            !StationBlocks.NeedsTheTown(s) && GlassCoFlow.HasGuardedLetterShortOfGlass(s, c);

        /// <summary>
        /// Onde a lupa abre: o cliente pendente, a Glass Co. quando ela é a prioridade, senão a oficina. HTML: enter (o
        /// último destino, de.lastDest, ainda não vai para o save).
        /// </summary>
        public static string FocusOnOpen(GameState s, IGameContent c)
        {
            if (GlassCoFirst(s, c)) return GlassCo;
            return StationBlocks.NeedsTheTown(s) ? s.CurrentOrder : Home;
        }
    }
}
