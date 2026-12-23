namespace Glasswright.Core.Windows
{
    /// <summary>O tipo de arco do vão, a 1ª parte de NV.arcoNome.</summary>
    public enum ArchKind
    {
        /// <summary>Sem arco (retangular, óculo, meia-lua…).</summary>
        None,

        /// <summary>"arco pleno": a flecha chega à metade da largura (com folga de 2,5 cm).</summary>
        Round,

        /// <summary>"arco abatido": a flecha fica abaixo da metade da largura.</summary>
        Segmental,

        /// <summary>"ogiva": a lanceta.</summary>
        Pointed,
    }
}
