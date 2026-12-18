namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · um item da barra de dicas da montagem (HTML: it(ks, t) do gwDicasRender): as teclas ou botões, que podem
    /// faltar, e a chave do texto na tabela UI.
    /// </summary>
    public readonly struct TableHintItem
    {
        public TableHintItem(string textKey, params string[] keys)
        {
            TextKey = textKey;
            Keys = keys;
        }

        /// <summary>A chave do texto (bench.hints.*).</summary>
        public string TextKey { get; }

        /// <summary>As teclas ("Esc", "Q") ou os botões do gamepad ("A", "LB"), na ordem do HTML.</summary>
        public string[] Keys { get; }
    }
}
