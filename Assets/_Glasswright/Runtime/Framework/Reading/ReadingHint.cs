namespace Glasswright.Framework.Reading
{
    /// <summary>Qual dica mostrar (GWDLG): o texto localizado fica na tabela UI.</summary>
    public enum ReadingHint
    {
        /// <summary>"clique para continuar".</summary>
        Click,

        /// <summary>"Enter para continuar".</summary>
        Enter,

        /// <summary>"A para continuar" (glifo do controle ativo).</summary>
        ButtonA,

        /// <summary>"toque para continuar".</summary>
        Tap,

        /// <summary>"clique para fechar": último texto da sequência.</summary>
        Close,

        /// <summary>Dica da legenda (GWDLG.legenda).</summary>
        Caption,
    }
}
