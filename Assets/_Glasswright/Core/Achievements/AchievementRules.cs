using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.House;
using Glasswright.Core.State;

namespace Glasswright.Core.Achievements
{
    /// <summary>
    /// D11 · quando cada conquista está cumprida, só pelo estado do jogo: nenhuma depende de preset, tempo ou pontuação.
    /// Não aloca, para poder ser olhada a cada quadro. HTML: Y0, W8, so.
    /// </summary>
    public static class AchievementRules
    {
        /// <summary>Os doze vitrais com segredo (HTML: U3).</summary>
        public static readonly IReadOnlyList<string> StainedGlasses =
            new[] { "V01", "V02", "V03", "V04", "V05", "V06", "V07", "V08", "V09", "V10", "B01", "B02" };

        private const string Classic = "classico";
        private const string Lead = "chumbo";
        private const string Frame = "estrutura";
        private const string Radial = "radial";
        private const int RecordsForCollection = 3;

        private static readonly string[] Cuts = { Classic, Lead, Frame, Radial };
        private static readonly string[] Campaign = { "E01", "E02", "E03", "E04", "E05", "E06", "E07", "E08", "E09", "E10" };
        private static readonly string[] Epilogue = { "E11", "E12" };

        public static bool IsMet(AchievementId id, GameState s, IGameContent c)
        {
            switch (id)
            {
                case AchievementId.FirstLight: return Delivered(s, "E01");
                case AchievementId.BirdsInTheParlour: return Delivered(s, "E02");
                case AchievementId.AlongTheLead: return AnyBuiltIn(s, c, Lead);
                case AchievementId.OnlyWhatBroke: return Delivered(s, "E04");
                case AchievementId.FullChapel: return Delivered(s, "E05");
                case AchievementId.FrameFirst: return AnyBuiltIn(s, c, Frame);
                case AchievementId.InsideOut: return AnyBuiltIn(s, c, Radial);
                case AchievementId.GlaziersEyes: return Delivered(s, "E07");
                case AchievementId.RoseWindow: return Delivered(s, "E10");
                case AchievementId.FourCuts: return AnyBuiltInEveryCut(s, c);
                case AchievementId.FoundInTheGlass: return s.Secrets.Count >= 1;
                case AchievementId.NothingEscapes: return EverySecret(s);
                case AchievementId.RecordCollection: return RecordCabinet.CatalogCount(s) >= RecordsForCollection;
                case AchievementId.TheTownLightsUp: return AllDelivered(s, Campaign);
                case AchievementId.AfterTheCredits: return AllDelivered(s, Epilogue);
                default: return false;
            }
        }

        private static bool Delivered(GameState s, string orderId) => s.Orders[orderId] == OrderStage.Delivered;

        private static bool AllDelivered(GameState s, string[] orders)
        {
            foreach (var id in orders)
                if (!Delivered(s, id)) return false;
            return true;
        }

        private static bool EverySecret(GameState s)
        {
            for (var i = 0; i < StainedGlasses.Count; i++)
                if (!s.Secrets.ContainsKey(StainedGlasses[i])) return false;
            return true;
        }

        private static bool AnyBuiltIn(GameState s, IGameContent c, string cut)
        {
            for (var i = 0; i < StainedGlasses.Count; i++)
                if (BuiltIn(s, c, StainedGlasses[i], cut)) return true;
            return false;
        }

        private static bool AnyBuiltInEveryCut(GameState s, IGameContent c)
        {
            for (var i = 0; i < StainedGlasses.Count; i++)
            {
                var all = true;
                foreach (var cut in Cuts) all &= BuiltIn(s, c, StainedGlasses[i], cut);
                if (all) return true;
            }
            return false;
        }

        // HTML: so(e), os cortes montados para a galeria e o da encomenda entregue desse vitral.
        private static bool BuiltIn(GameState s, IGameContent c, string stainedGlass, string cut)
        {
            if (s.GalleryCuts.TryGetValue(stainedGlass, out var cuts) && cuts.Contains(cut)) return true;
            foreach (var id in Campaign)
                if (IsDeliveredIn(s, c, id, stainedGlass, cut)) return true;
            foreach (var id in Epilogue)
                if (IsDeliveredIn(s, c, id, stainedGlass, cut)) return true;
            return false;
        }

        private static bool IsDeliveredIn(GameState s, IGameContent c, string id, string stainedGlass, string cut) =>
            Delivered(s, id) && c.OrderStainedGlass(id) == stainedGlass && c.Cut(id) == cut;
    }
}
