namespace Glasswright.UI.Paper
{
    /// <summary>Uma gaveta de ferramenta (E02; HTML: .dr).</summary>
    public sealed class GlassCoDrawer
    {
        public GlassCoDrawer(string name, string status, bool on, bool inBook, bool gone)
        {
            Name = name;
            Status = status;
            On = on;
            InBook = inBook;
            Gone = gone;
        }

        public string Name { get; }

        /// <summary>O preço, ou onde a ferramenta já está.</summary>
        public string Status { get; }

        public bool On { get; }

        public bool InBook { get; }

        /// <summary>Já comprada: a gaveta fica apagada.</summary>
        public bool Gone { get; }
    }
}
