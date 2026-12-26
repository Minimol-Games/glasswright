using System.Collections.Generic;

namespace Glasswright.Core.House
{
    /// <summary>O canhoto do cupom que foi no correio (HTML: SCR.discos post, #env).</summary>
    public sealed class CouponReceipt
    {
        public CouponReceipt(IReadOnlyList<string> recordIds, int total, int arrivalDay)
        {
            RecordIds = recordIds;
            Total = total;
            ArrivalDay = arrivalDay;
        }

        public IReadOnlyList<string> RecordIds { get; }

        public int Total { get; }

        public int ArrivalDay { get; }
    }
}
