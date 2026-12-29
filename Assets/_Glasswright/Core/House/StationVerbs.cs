using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>Os verbos das estações que mudam com o estado (C01–C03; HTML: GWverboCasa).</summary>
    public static class StationVerbs
    {
        /// <summary>
        /// O verbo da estação <paramref name="station"/>: o lençol vence tudo; a mesa diz o que falta quando bloqueada
        /// (GWbloqMesa), "Levar ao caixote" com os painéis nela e "Montar o vitral" no resto. Com prancha da
        /// galeria, o verbo é o dela (NV.galVerbo). O caixote do pátio segue a expedição.
        /// </summary>
        public static StationVerb For(GameState s, IGameContent c, string room, string station)
        {
            if (DustSheets.IsCovered(s, room, station)) return StationVerb.PullSheet;
            if (room == RoomIds.Yard && station == "caixote") return Crate(s, c);
            if (room == RoomIds.Yard && station == "carroca") return GalleryFlow.CanShip(s) ? StationVerb.SendToBath : StationVerb.Look;
            if (room != RoomIds.Workshop || station != "mesa") return Fixed(room, station);
            if (GalleryOwnsTheTable(s))
                return s.ActiveBoard.Stage == BoardStage.Built ? StationVerb.TakeToTheCrate : StationVerb.BuildTheGalleryWindow;
            if (StationBlocks.For(s, c, room, station) != StationBlock.None) return StationVerb.SeeWhatsMissing;
            return s.Panels == PanelsLocation.Table ? StationVerb.TakeToTheCrate : StationVerb.BuildTheWindow;
        }

        // HTML: f.kind === "room" ("Atravessar"), GWVERBOS e, sem verbo na tabela, "Olhar" para as de perto (kind "zoom").
        // A estante de pranchas (cav) tem o verbo do NV.galVerbo, "Ver a estante", e não o "Abrir a pasta" da tabela.
        private static StationVerb Fixed(string room, string station)
        {
            if (StationLabels.IsDoor(room, station)) return StationVerb.Cross;
            switch (station)
            {
                case "cor": return StationVerb.Open;
                case "cad": return StationVerb.OpenTheNotebook;
                case "porta":
                case "portao": return StationVerb.OpenTheMap;
                case "mem": return StationVerb.LookAtTheMemories;
                case "prat": return StationVerb.SeeTheTools;
                case "vit": return StationVerb.SeeTheGramophone;
                case "vidros":
                case "cav": return StationVerb.SeeTheRack;
                case "gato": return StationVerb.StrokeTheCat;
                case "lata": return StationVerb.LookAtTheTin;
                case "quadro": return StationVerb.LookAtTheBoard;
                case "cal": return StationVerb.LookAtTheCalendar;
                case "foto": return StationVerb.LookAtThePhoto;
                case "placa": return StationVerb.LookAtTheSign;
                case "vidi":
                case "vitr":
                case "forno":
                case "egua":
                case "muro": return StationVerb.Look;
                default: return StationVerb.Own;
            }
        }

        // HTML: NV.galVerbo com o NV.galCede: a encomenda só fica com o verbo quando a prancha já saiu da mesa.
        private static bool GalleryOwnsTheTable(GameState s) => s.ActiveBoard != null &&
            (s.ActiveBoard.Stage == BoardStage.Card || !GalleryFlow.OrderTakesTheTable(s));

        // C15 · sem a tela da expedição, o caixote do pátio mostra os verbos dela (HTML: "Embalar tudo de uma vez" e hLoad).
        // O painel e o caixote da galeria vêm antes (HTML: NV.galVerbo).
        private static StationVerb Crate(GameState s, IGameContent c)
        {
            if (s.ActiveBoard?.Stage == BoardStage.Built) return StationVerb.PackForBath;
            if (s.ActiveBoard?.Stage == BoardStage.Crate) return StationVerb.SeeTheCrate;
            if (string.IsNullOrEmpty(s.CurrentOrder)) return StationVerb.SeeTheCrate;
            if (s.Panels == PanelsLocation.Yard) return StationVerb.PackEverything;
            if (s.Panels != PanelsLocation.Crate) return StationVerb.SeeTheCrate;
            return c.IsCityOrder(s.CurrentOrder) ? StationVerb.LoadTheCart : StationVerb.SendWithTobin;
        }
    }
}
