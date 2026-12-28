using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C01 · os papéis presos no quadro de encomendas: a ficha grande da encomenda em produção (ou da 1ª carta guardada)
    /// e as duas últimas entregues. HTML: ew.
    /// </summary>
    public sealed class OrderBoardSheet
    {
        /// <summary>Medida, na mesa, embalada e instalada (HTML: gwNm).</summary>
        public const int StepCount = 4;

        /// <summary>Quantas entregues cabem no quadro (HTML: slice(-2)).</summary>
        public const int PastCount = 2;

        /// <summary>A encomenda da ficha grande; null deixa só o lugar tracejado.</summary>
        public string Order { get; private set; }

        /// <summary>A ficha é de uma carta guardada: rabiscos no lugar do andamento (HTML: gq).</summary>
        public bool Guarded { get; private set; }

        /// <summary>A 1ª família que falta para a carta guardada; null quando o vidro dá ou a ficha não é guardada.</summary>
        public string WaitingFor { get; private set; }

        /// <summary>Encomenda por carta: a ficha diz "por carta" no lugar do endereço (HTML: NV.postal).</summary>
        public bool ByLetter { get; private set; }

        /// <summary>O andamento da encomenda em produção (HTML: gwSt).</summary>
        public bool[] Done { get; } = new bool[StepCount];

        /// <summary>O próximo passo, ou −1 com tudo feito (HTML: gwNext).</summary>
        public int Next { get; private set; } = -1;

        /// <summary>As entregues, da mais nova para a mais velha na ordem da história.</summary>
        public List<string> Past { get; } = new List<string>();

        public static OrderBoardSheet Of(GameState s, IGameContent c)
        {
            var sheet = new OrderBoardSheet();
            var guarded = s.CurrentOrder == null && s.Glass != null && s.Glass.Guarded.Count > 0 ? s.Glass.Guarded[0] : null;
            sheet.Order = s.CurrentOrder ?? guarded;
            sheet.Guarded = guarded != null;
            if (sheet.Order != null) sheet.ByLetter = !c.IsCityOrder(sheet.Order);
            if (guarded != null)
            {
                var missing = GlassFlow.Shortfall(s, c, guarded);
                if (missing.Count > 0)
                    foreach (var family in missing.Families)
                    {
                        sheet.WaitingFor = family;
                        break;
                    }
            }
            else if (sheet.Order != null) sheet.Track(s);

            for (var i = c.OrderSequence.Count - 1; i >= 0 && sheet.Past.Count < PastCount; i--)
                if (s.Orders[c.OrderSequence[i]] == OrderStage.Delivered) sheet.Past.Add(c.OrderSequence[i]);
            return sheet;
        }

        private void Track(GameState s)
        {
            var onCart = s.Panels == PanelsLocation.Cart;
            Done[0] = s.Measured || ByLetter;
            Done[1] = s.Built || onCart || s.Panels == PanelsLocation.Table || s.Panels == PanelsLocation.Installed;
            Done[2] = s.Shipped || onCart || s.Installed;
            Done[3] = s.Installed;
            for (var i = 0; i < StepCount && Next < 0; i++)
                if (!Done[i]) Next = i;
        }
    }
}
