namespace Glasswright.Framework.Picking
{
    /// <summary>Onde a etiqueta do foco fica na tela (HTML: S_ e os lblX/lblY de cada alvo).</summary>
    public enum LabelPlacement
    {
        /// <summary>Em cima do objeto, no meio dele.</summary>
        AboveTheObject = 0,

        /// <summary>No ponto do foco (o alfinete do mapa), com o deslocamento do Inspector.</summary>
        AtTheAnchor,

        /// <summary>Fixa no meio do rodapé (HTML: lblX 50, lblY 99), para não cobrir a carta.</summary>
        ScreenFoot,

        /// <summary>Sem etiqueta: a tecla e o verbo vão para a pílula do canto (HTML: o alvo vazio, G0()).</summary>
        CornerPill,
    }
}
