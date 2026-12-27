using Glasswright.Core.Content;
using Glasswright.Core.Glass;
using Glasswright.Core.State;

namespace Glasswright.Core.Flow
{
    /// <summary>
    /// A12 · auto-reparo anti-soft-lock: conserta cada incoerência e, se ainda não houver saída, devolve uma.
    /// Semântica final dos embrulhos do HTML: o da galeria (L24003) roda antes do base (NV.arruma, L17023).
    /// A apresentação chama isto pelo vigia (a cada 3 s, depois de 2 leituras ruins) e mostra os bilhetes.
    /// </summary>
    public static class RepairFlow
    {
        public static RepairResult Repair(GameState s, IGameContent c)
        {
            var result = new RepairResult();

            // ---------- galeria e agenda (embrulho L24003) ----------
            foreach (var t in GuidanceRules.Incoherences(s, c))
            {
                switch (t.Kind)
                {
                    case IncoherenceKind.BoardWithoutStainedGlass:
                    case IncoherenceKind.BoardInvalidStage:
                    case IncoherenceKind.BoardOnBusyTable:
                        GalleryFlow.ReturnToFolder(s);
                        result.Repaired.Add(t);
                        break;
                    case IncoherenceKind.GalleryUnlockLate:
                        s.GalleryUnlocked = true;
                        result.Repaired.Add(t);
                        break;
                    case IncoherenceKind.MissingBeat:
                        DayFlow.MigrateBeat(s, c);
                        result.Repaired.Add(t);
                        break;
                }
            }
            if (GuidanceRules.Exits(s, c).Count == 0 && !s.GalleryUnlocked && GuidanceRules.BuiltDesigns(s, c).Count > 0)
                result.PembrokeLetter = GlassSafety.UnlockGallery(s); // NV.galLiberar(porSeguranca)

            // ---------- a casa (NV.arruma) ----------
            GlassFlow.Init(s, c);
            foreach (var t in GuidanceRules.Incoherences(s, c))
            {
                switch (t.Kind)
                {
                    case IncoherenceKind.OrphanLetter:
                        s.Mail.Add(MailItem.Order(t.OrderId));
                        s.MailDone = false;
                        break;
                    case IncoherenceKind.GuardedButAccepted:
                        s.Glass.Guarded.Remove(t.OrderId);
                        break;
                    case IncoherenceKind.StaleMail:
                        s.Mail.RemoveAll(m => m.Kind == MailKind.Order && m.OrderId == t.OrderId);
                        s.MailDone = s.Mail.Count == 0;
                        break;
                    case IncoherenceKind.AcceptedOrphan:
                        if (string.IsNullOrEmpty(s.CurrentOrder)) OrderFlow.Accept(s, c, t.OrderId);
                        else
                        {
                            s.Orders[t.OrderId] = OrderStage.Letter;
                            s.Mail.Add(MailItem.Order(t.OrderId));
                            s.MailDone = false;
                        }
                        break;
                    case IncoherenceKind.CurrentDelivered:
                        DayFlow.NewDay(s, c);
                        break;
                    case IncoherenceKind.CurrentWithoutStage:
                        s.Orders[s.CurrentOrder] = OrderStage.Accepted;
                        break;
                    case IncoherenceKind.AcceptedWithoutCurrent:
                        s.Accepted = false;
                        break;
                    default:
                        continue;
                }
                result.Repaired.Add(t);
            }

            // ---------- ainda sem saída: devolve uma ----------
            if (GuidanceRules.Exits(s, c).Count == 0)
            {
                var guarded = s.Glass.Guarded.Count > 0 ? s.Glass.Guarded[0] : null;
                var noCurrent = string.IsNullOrEmpty(s.CurrentOrder);
                if (noCurrent && guarded != null && !GlassFlow.HasGlassFor(s, c, guarded))
                {
                    var missing = GlassFlow.Shortfall(s, c, guarded);
                    foreach (var f in missing.Families) s.Glass.Stock.Set(f, GlassRules.RoundTenth(s.Glass.Stock.Get(f) + missing.Get(f)));
                    result.GlassOnCredit = true;
                }
                else if (noCurrent && s.Mail.Count == 0)
                {
                    var next = GuidanceRules.NextUnarrived(s, c);
                    if (next != null)
                    {
                        s.Glass.Guarded.Clear();
                        OrderFlow.Arrive(s, c, next);
                    }
                    else if (GuidanceRules.AllDelivered(s, c))
                    {
                        s.MailDone = true;
                        result.ReachedEnd = true;
                    }
                }
            }
            s.MailDone = s.Mail.Count == 0;
            return result;
        }
    }
}
