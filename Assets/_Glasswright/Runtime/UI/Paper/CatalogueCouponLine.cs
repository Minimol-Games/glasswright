namespace Glasswright.UI.Paper
{
    /// <summary>Uma linha do cupom de pedido (E04; HTML: .cupom .ln).</summary>
    public sealed class CatalogueCouponLine
    {
        public CatalogueCouponLine(string recordId, string title, string price)
        {
            RecordId = recordId;
            Title = title;
            Price = price;
        }

        public string RecordId { get; }

        public string Title { get; }

        public string Price { get; }
    }
}
