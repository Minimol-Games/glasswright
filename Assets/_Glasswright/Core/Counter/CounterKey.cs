namespace Glasswright.Core.Counter
{
    /// <summary>Os comandos do balcão; o que cada um faz depende do <see cref="CounterLevel"/> (HTML: SCR.loja key).</summary>
    public enum CounterKey
    {
        Left,
        Right,
        Up,
        Down,

        /// <summary>"+": mais 0,1 m².</summary>
        More,

        /// <summary>"−": menos 0,1 m².</summary>
        Less,

        /// <summary>Enter: anota a peça, paga no livro ou responde à pergunta.</summary>
        Confirm,

        /// <summary>Espaço: a próxima fala do Sr. Hale.</summary>
        Talk,

        /// <summary>Tab: entre a prateleira e o livro.</summary>
        SwitchLevel,

        /// <summary>Del: risca a linha do livro.</summary>
        CrossOut,

        /// <summary>P: toca a sineta.</summary>
        Pay,

        /// <summary>Esc.</summary>
        Back,
    }
}
