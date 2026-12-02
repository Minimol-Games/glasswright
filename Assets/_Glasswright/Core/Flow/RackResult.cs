namespace Glasswright.Core.Flow
{
    /// <summary>Resultado de levar uma prancha da estante para a mesa (NV.prsLevar).</summary>
    public enum RackResult
    {
        /// <summary>A prancha foi para a mesa; a que estava lá voltou à estante com o progresso.</summary>
        OnTable,

        /// <summary>Não há prancha nessa posição.</summary>
        NotFound,

        /// <summary>Os painéis de um cliente estão sendo montados na mesa.</summary>
        TableBusyWithOrder,

        /// <summary>O painel pronto ainda ocupa a mesa (montado ou no caixote).</summary>
        BuiltBoardOnTable,

        /// <summary>A prancha ainda não tem o vidro.</summary>
        ShortOfGlass,
    }
}
