using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D08 · a medida de um tapete de feltro para um grupo de peças (HTML: _medidaTapete): a célula (o maior lado das
    /// caixas, no mínimo 40, mais 10), as colunas, a borda de 18 px e o tamanho do tapete.
    /// </summary>
    public readonly struct MatMeasure
    {
        public MatMeasure(double cell, int columns, int rows, double pad)
        {
            Cell = cell;
            Columns = columns;
            Rows = rows;
            Pad = pad;
        }

        public double Cell { get; }
        public int Columns { get; }
        public int Rows { get; }
        public double Pad { get; }

        /// <summary>Largura e altura: colunas × célula e linhas × célula, mais a borda dos dois lados.</summary>
        public double2 Size => new double2(Columns * Cell + Pad * 2, Rows * Cell + Pad * 2);
    }
}
