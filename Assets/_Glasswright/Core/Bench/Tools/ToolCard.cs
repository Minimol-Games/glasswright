namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// E08 · um cartão de ferramenta nova (HTML: GWL8 CARTOES): a tecla (e a segunda, do espalhar e juntar), a demo, se
    /// vem da Glass Co. ou do estojo da Ada, e por qual cartão ele conta como visto. Os textos ficam na tabela UI, em
    /// bench.card.&lt;id&gt;.name, does, ada e how.
    /// </summary>
    public sealed class ToolCard
    {
        public ToolCard(string id, string key, string demo, bool store = false, string key2 = null, string group = null)
        {
            Id = id;
            Key = key;
            Key2 = key2;
            Demo = demo;
            Store = store;
            Group = group ?? id;
        }

        /// <summary>O id do cartão (HTML: a chave de CARTOES).</summary>
        public string Id { get; }

        /// <summary>A tecla do "Como se usa", ou null (HTML: tecla).</summary>
        public string Key { get; }

        /// <summary>A segunda tecla, ou null (HTML: tecla2).</summary>
        public string Key2 { get; }

        /// <summary>A animação de "Como funciona" (HTML: dm, as DEMOS).</summary>
        public string Demo { get; }

        /// <summary>Vem da Merrowby Glass Co., não do estojo da Ada (HTML: loja).</summary>
        public bool Store { get; }

        /// <summary>O id que fica como visto (HTML: c.de || id).</summary>
        public string Group { get; }
    }
}
