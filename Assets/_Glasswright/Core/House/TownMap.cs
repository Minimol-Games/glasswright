using System.Collections.Generic;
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
        /// Onde a lupa abre: o cliente pendente; senão o último destino (a Glass Co. só aberta); senão a oficina. A Glass
        /// Co. vence tudo quando é a prioridade. HTML: enter (Ch, de.lastDest, NV.fornAberto, NV.fornGuard).
        /// </summary>
        public static string FocusOnOpen(GameState s, IGameContent c)
        {
            if (GlassCoFirst(s, c)) return GlassCo;
            if (StationBlocks.NeedsTheTown(s)) return s.CurrentOrder;
            var last = s.LastDestination;
            if (IsDestination(last) && (last != GlassCo || GlassCoFlow.IsOpen(s, c))) return last;
            return Home;
        }

        /// <summary>Guarda o destino escolhido no mapa (HTML: de.lastDest = id, nas memórias e na ida à Glass Co.).</summary>
        public static void Remember(GameState s, string destination) => s.LastDestination = destination;

        /// <summary>
        /// A linha em itálico da etiqueta (HTML: z_ — NV.cidade[id] ? k_(id) : forn fechada ? "fechada por ora" : sub).
        /// </summary>
        public static MapTagLine TagLine(GameState s, IGameContent c, string id)
        {
            if (id == Home) return MapTagLine.GoHome;
            if (id == GlassCo) return GlassCoFlow.IsOpen(s, c) ? MapTagLine.GlassAndTools : MapTagLine.Closed;
            // HTML: k_(id).
            if (s.Orders[id] == OrderStage.Delivered) return MapTagLine.Delivered;
            if (s.CurrentOrder != id) return MapTagLine.LetterInTheMail;
            if (s.Installed) return MapTagLine.Delivered;
            if (!s.Measured) return MapTagLine.Visit;
            return s.Panels == PanelsLocation.Cart ? MapTagLine.Installation : MapTagLine.InProduction;
        }

        /// <summary>O que há para fazer no destino, na etiqueta em foco (HTML: GWmv.acao).</summary>
        public static MapTagAction TagAction(GameState s, IGameContent c, string id)
        {
            if (id == Home) return MapTagAction.GoHome;
            if (id == GlassCo) return GlassCoFlow.IsOpen(s, c) ? MapTagAction.BuyGlass : MapTagAction.Closed;
            if (s.Orders[id] == OrderStage.Delivered) return MapTagAction.SeeKeepsake;
            if (s.CurrentOrder != id || !StationBlocks.NeedsTheTown(s)) return MapTagAction.NothingToday;
            // HTML: 735725de, "o vitral ainda está na oficina", não aparece: medida a janela, Ch() já pede o caixote na carroça.
            return s.Measured ? MapTagAction.InstallWindow : MapTagAction.MeasureWindow;
        }

        /// <summary>A dica no alto da tela (HTML: hint0).</summary>
        public static MapHint Hint(GameState s, IGameContent c)
        {
            var needsTheTown = StationBlocks.NeedsTheTown(s);
            var target = GuidanceRules.GlassTarget(s);
            if (!needsTheTown && target != null && !GlassFlow.HasGlassFor(s, c, target) && s.Glass.Ordered == null && s.Glass.Cargo == null)
                return MapHint.BuyGlass;
            if (needsTheTown) return MapHint.NextStop;
            if (s.Accepted)
                return s.Installed ? MapHint.GoHome : s.CurrentKind == OrderKind.Letter ? MapHint.ByLetter : MapHint.StillInWorkshop;
            if (!GlassCoFlow.IsOpen(s, c)) return MapHint.NothingToDo;
            return GuidanceRules.IsFreeDay(s, c) ? MapHint.FreeDay : MapHint.GlassCoOpen;
        }

        /// <summary>
        /// Os postais dos clientes de fora já atendidos, na ordem das encomendas. Só o da E09 vai de barco (HTML: o envio
        /// com "barco", "vapor", "navio", "cais" ou "mar").
        /// </summary>
        public static List<MapPostcard> Postcards(GameState s, IGameContent c)
        {
            var cards = new List<MapPostcard>();
            foreach (var id in c.OrderSequence)
                if (!c.IsCityOrder(id) && s.Orders[id] == OrderStage.Delivered)
                    cards.Add(new MapPostcard(id, cards.Count % PostcardSlots, id == "E09"));
            return cards;
        }

        /// <summary>Quantos postais cabem no alto do mapa.</summary>
        public const int PostcardSlots = 3;

        // HTML: Sf.some((q) => q.id === de.lastDest).
        private static bool IsDestination(string id) =>
            id == Home || id == GlassCo || id == "E01" || id == "E02" || id == "E05";
    }
}
