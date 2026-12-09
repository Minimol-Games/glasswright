namespace Glasswright.Core.Bench.Table
{
    /// <summary>D03 · o que o pano fez com um aperto do botão principal (<see cref="TableCleaning.Press"/>).</summary>
    public enum ClothPress
    {
        /// <summary>Nada: o aperto segue para pegar peças.</summary>
        None,

        /// <summary>O pano pegou o aperto (traço, varrida, clique ou limpeza rápida).</summary>
        Cloth,

        /// <summary>Peça da bandeja fora do pano: mostra a dica de limpar e não pega a peça.</summary>
        Hint,
    }
}
