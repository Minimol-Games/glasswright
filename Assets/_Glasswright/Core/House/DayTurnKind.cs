namespace Glasswright.Core.House
{
    /// <summary>O que acontece ao pedir para virar a folha (HTML: NV.virarPrev, tipo).</summary>
    public enum DayTurnKind
    {
        /// <summary>"cartas": há cartas por abrir; o botão leva à correspondência.</summary>
        Letters,

        /// <summary>"charrete": a charrete ainda está carregada; o botão leva ao pátio.</summary>
        Cart,

        /// <summary>"nada": amanhã não chega nada e a encomenda segue aberta; "Ver no caderno" ou "Virar mesmo assim".</summary>
        Nothing,

        /// <summary>"ok": confirma e vira.</summary>
        Ok,
    }
}
