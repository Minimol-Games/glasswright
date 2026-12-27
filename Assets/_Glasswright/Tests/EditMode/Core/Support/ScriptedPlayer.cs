using System.Text;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Jogador roteirizado (Fase 1): joga a demo só pelas regras do Core, fazendo sempre o próximo passo, como o
    /// tests/v10/auto3.js da v10.3. Reproduz os atalhos do roteiro original: vidCheat antes de cada aceite e um ciclo da
    /// galeria (V02 clássico 108) no primeiro dia livre.
    /// </summary>
    public static class ScriptedPlayer
    {
        private const int MaxSteps = 500;

        /// <param name="afterStep">Chamado depois de cada passo; o estado que ele devolve segue o jogo (ex.: salvar e recarregar).</param>
        public static GameState PlayDemo(IGameContent c, StringBuilder log, System.Func<GameState, GameState> afterStep = null)
        {
            var s = NewGameFactory.Create(c);
            var galleryDone = false;

            for (var i = 0; i < MaxSteps; i++)
            {
                if (GuidanceRules.AllDelivered(s, c) && s.Mail.Count == 0) break;
                var step = GuidanceRules.NextStep(s, c);
                log.AppendLine($"dia {s.Day} batida {s.Beat} xelins {s.Coins}: {step.Kind} {step.OrderId}");

                switch (step.Kind)
                {
                    case NextStepKind.OpenOrderLetter:
                        GlassCheat(s);
                        MailFlow.ReadNext(s, c);
                        break;
                    case NextStepKind.ReadMail:
                        MailFlow.ReadNext(s, c);
                        MailFlow.FirstPostman(s, c);
                        break;
                    case NextStepKind.MeasureWindow:
                        ProductionFlow.Measure(s);
                        break;
                    case NextStepKind.BuildOnTable:
                        ProductionFlow.CompleteOnBench(s);
                        break;
                    case NextStepKind.CarryPanelsToYard:
                        ProductionFlow.CarryToYard(s);
                        break;
                    case NextStepKind.PackAndShip:
                    case NextStepKind.PackAndLoad:
                        ProductionFlow.Pack(s);
                        ProductionFlow.LoadCart(s);
                        break;
                    case NextStepKind.DispatchWithTobin:
                        OrderFlow.Deliver(s, c, s.CurrentOrder);
                        DayFlow.TurnDay(s, c);
                        break;
                    case NextStepKind.InstallWindow:
                        ProductionFlow.Install(s, c);
                        OrderFlow.Deliver(s, c, s.CurrentOrder);
                        DayFlow.TurnDay(s, c);
                        break;
                    case NextStepKind.TurnPage:
                        if (!galleryDone && s.GalleryUnlocked && GuidanceRules.IsFreeDay(s, c))
                        {
                            galleryDone = true;
                            GalleryFlow.Take(s, c, new BoardRequest("V02", "classico", 108, "real"), quickOrderIfShort: false);
                            break;
                        }
                        DayFlow.TurnDay(s, c);
                        break;
                    case NextStepKind.BuildGalleryBoard:
                        GalleryFlow.CompleteOnBench(s);
                        break;
                    case NextStepKind.CarryGalleryToCrate:
                        GalleryFlow.Pack(s);
                        break;
                    case NextStepKind.ShipGalleryToBath:
                        GalleryFlow.Ship(s);
                        DayFlow.TurnDay(s, c);
                        break;
                    default:
                        log.AppendLine("passo sem ação no roteiro: " + step.Kind);
                        return s;
                }
                if (afterStep != null) s = afterStep(s);
            }
            return s;
        }

        /// <summary>HTML: __blk.vidCheat — o roteiro original enche a estante antes de abrir cada carta de encomenda.</summary>
        private static void GlassCheat(GameState s)
        {
            if (s.Glass == null) return;
            foreach (var f in GlassFlow.Families) s.Glass.Stock.Set(f, 9);
        }
    }
}
