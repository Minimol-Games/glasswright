namespace Glasswright.Core.Bench.Table
{
    /// <summary>D06 · a barra de dicas da solda embaixo da mesa (HTML: _gwUI, o .gw-dicas-solda e a chave _uiK).</summary>
    public enum SolderHints
    {
        /// <summary>Sem barra: fora da espera, na cascata ou na solda automática (HTML: "").</summary>
        None,

        /// <summary>Segurar, soltar na faixa dourada, e as teclas (HTML: "g").</summary>
        Gesture,

        /// <summary>Clicar em cada junção marcada (HTML: "c").</summary>
        Click,
    }
}
