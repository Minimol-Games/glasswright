namespace Glasswright.Core.House
{
    /// <summary>
    /// Uma casa-chave desenhada na planta: o destino, o tipo do desenho (HTML: GWCASAS[id][0] — ofi, pad, davy, glass,
    /// cap) e a base, em pixels do canvas (Sf + o deslocamento do GWCASAS).
    /// </summary>
    public readonly struct MapKeyHouse
    {
        public MapKeyHouse(string id, string kind, double x, double y)
        {
            Id = id;
            Kind = kind;
            X = x;
            Y = y;
        }

        public string Id { get; }
        public string Kind { get; }
        public double X { get; }
        public double Y { get; }
    }
}
