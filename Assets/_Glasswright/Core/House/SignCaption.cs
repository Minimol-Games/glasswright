namespace Glasswright.Core.House
{
    /// <summary>A legenda de perto da placa da porta: encomenda em produção e vidro a caminho.</summary>
    public readonly struct SignCaption
    {
        public SignCaption(bool orderInProgress, bool glassComing)
        {
            OrderInProgress = orderInProgress;
            GlassComing = glassComing;
        }

        public bool OrderInProgress { get; }

        public bool GlassComing { get; }
    }
}
