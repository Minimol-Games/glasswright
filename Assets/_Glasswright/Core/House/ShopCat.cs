namespace Glasswright.Core.House
{
    /// <summary>
    /// O gato da loja (C01) muda de lugar com a hora: o canto do balcão de manhã, a poça de sol do janelão à tarde e
    /// o canto da lamparina à noite. HTML: catSync (CASA-05), <c>h = clamp(hour, 0, 2)</c>, <c>spots[h]</c>.
    /// </summary>
    public static class ShopCat
    {
        public const int Counter = 0;
        public const int SunPool = 1;
        public const int Lamp = 2;
        public const int Count = 3;

        public static int Spot(int hour) => hour < Counter ? Counter : hour > Lamp ? Lamp : hour;
    }
}
