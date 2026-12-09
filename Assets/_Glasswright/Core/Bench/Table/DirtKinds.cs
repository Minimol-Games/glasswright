using System;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>D03 · o tipo de sujeira pelo cômodo do cliente e os ids do HTML.</summary>
    public static class DirtKinds
    {
        /// <summary>
        /// O tipo de sujeira do cômodo (M2.comodo). HTML: gr, V = { biblioteca: "fuligem", estufa: "musgo", lanterna:
        /// "sal", capela: "cera", nave: "cera", estacao: "fuligem" }[M] || "poeira".
        /// </summary>
        public static DirtKind ForRoom(string room) => room switch
        {
            "biblioteca" => DirtKind.Soot,
            "estufa" => DirtKind.Moss,
            "lanterna" => DirtKind.Salt,
            "capela" => DirtKind.Wax,
            "nave" => DirtKind.Wax,
            "estacao" => DirtKind.Soot,
            _ => DirtKind.Dust,
        };

        /// <summary>O id do tipo no HTML (chave de N9).</summary>
        public static string HtmlId(DirtKind kind) => kind switch
        {
            DirtKind.Dust => "poeira",
            DirtKind.Soot => "fuligem",
            DirtKind.Moss => "musgo",
            DirtKind.Salt => "sal",
            DirtKind.Wax => "cera",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        /// <summary>O tipo pelo id do HTML.</summary>
        public static DirtKind FromHtmlId(string id) => id switch
        {
            "poeira" => DirtKind.Dust,
            "fuligem" => DirtKind.Soot,
            "musgo" => DirtKind.Moss,
            "sal" => DirtKind.Salt,
            "cera" => DirtKind.Wax,
            _ => throw new ArgumentOutOfRangeException(nameof(id), id, "tipo de sujeira desconhecido"),
        };
    }
}
