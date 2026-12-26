using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// As estações que, no estado atual, só respondem com uma legenda em vez da ação (C01–C03; HTML: q_, lido por Mw
    /// antes de abrir tela, atravessar ou dar zoom).
    /// </summary>
    public static class StationBlocks
    {
        /// <summary>
        /// O bloqueio da estação <paramref name="station"/> do cômodo <paramref name="room"/>. Diferenças do q_: a mesa com prancha da galeria fica com
        /// a galeria (NV.galStation, antes do Mw), salvo quando a encomenda vem primeiro; a falta de vidro só conta para a encomenda da mesa, não para uma carta guardada; o cavalete vira a
        /// estante de pranchas (NV.galStation) e nunca chega ao q_.
        /// </summary>
        public static StationBlock For(GameState s, IGameContent c, string room, string station)
        {
            switch (room)
            {
                case RoomIds.Shop:
                    if (station == "porta") return Outside(s, c);
                    if (station == "cor") return s.MailDone ? StationBlock.NoNewMail : StationBlock.None;
                    break;
                case RoomIds.Workshop:
                    if (station == "mesa") return Table(s, c);
                    if (station == "vidros") return ZoomCaptions.AnyBuilt(s) ? StationBlock.None : StationBlock.RackBeforeFirstWindow;
                    break;
                case RoomIds.Yard:
                    if (station == "portao") return Outside(s, c);
                    if (station == "caixote") return Crate(s);
                    break;
            }
            return StationBlock.None;
        }

        /// <summary>
        /// O rótulo do foco fica apagado: a mesa ou a estante de vidro só respondem com legenda (HTML: GWbloqMesa).
        /// </summary>
        public static bool DimsTheLabel(GameState s, IGameContent c, string room, string station) =>
            room == RoomIds.Workshop && (station == "mesa" || station == "vidros") && For(s, c, room, station) != StationBlock.None;

        // HTML: Ch() || NV.fornAberto() ? "" : f21e1fe6.
        private static StationBlock Outside(GameState s, IGameContent c) =>
            NeedsTheTown(s) || GlassCoFlow.IsOpen(s, c) ? StationBlock.None : StationBlock.NothingOutside;

        /// <summary>
        /// A encomenda presencial ainda precisa sair de casa: medir a janela ou levar o caixote à instalação (HTML: Ch).
        /// </summary>
        public static bool NeedsTheTown(GameState s) =>
            s.CurrentOrder != null && s.CurrentKind == OrderKind.City && s.Accepted && !s.Installed
            && (!s.Measured || s.Panels == PanelsLocation.Cart);

        // HTML: q_.oficina.mesa.
        private static StationBlock Table(GameState s, IGameContent c)
        {
            // A prancha por montar volta à pasta antes de a encomenda usar a mesa; com o caixote pronto, a mesa já é dela.
            if (s.ActiveBoard != null && !(GalleryFlow.OrderTakesTheTable(s) && s.ActiveBoard.Stage == BoardStage.Crate))
                return StationBlock.None;
            if (!s.Accepted) return StationBlock.NoOrderYet;
            if (!s.Measured) return StationBlock.MeasureFirst;
            if (s.Built && s.Panels != PanelsLocation.Table) return StationBlock.TableFree;
            return GlassFlow.TableWaitsForGlass(s, c) ? StationBlock.GlassMissing : StationBlock.None;
        }

        // HTML: q_.patio.caixote ("enviado" é o caixote despachado: Shipped).
        private static StationBlock Crate(GameState s)
        {
            if (s.Panels == PanelsLocation.Yard || s.Panels == PanelsLocation.Crate) return StationBlock.None;
            if (s.Panels == PanelsLocation.Cart) return StationBlock.CrateOnCart;
            if (s.Installed || s.Shipped || s.Panels == PanelsLocation.Installed) return StationBlock.CrateEmptyDelivered;
            return StationBlock.CrateEmptyBeforeBuilt;
        }
    }
}
