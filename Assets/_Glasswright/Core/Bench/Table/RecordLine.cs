namespace Glasswright.Core.Bench.Table
{
    /// <summary>D11 · a linha do recorde no painel do fim (HTML: ds, os três ramos do F.novo e F.anterior).</summary>
    public enum RecordLine
    {
        /// <summary>Bateu o recorde de antes (HTML: novoRecorde(t3(F.anterior.t)), com a estrela).</summary>
        NewRecord,

        /// <summary>Primeiro tempo nesta chave (HTML: primeiroTempo, com a estrela).</summary>
        FirstTime,

        /// <summary>O recorde de antes ficou (HTML: recorde(t3(F.atual.t), F.atual.semAjuda)).</summary>
        Standing,
    }
}
