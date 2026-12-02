using System.Collections.Generic;
using Glasswright.Core.Economy;
using Glasswright.Core.Glass;

namespace Glasswright.Core.Content
{
    /// <summary>
    /// O conteúdo de que as regras precisam (encomendas, agenda, títulos). No jogo vem dos ScriptableObjects
    /// gerados a partir de Data/Html; nos testes, direto dos JSON.
    /// </summary>
    public interface IGameContent
    {
        /// <summary>Ordem das encomendas da demo (HTML: NV.ordem = E01, E02, E03, E05, E06, E09).</summary>
        IReadOnlyList<string> OrderSequence { get; }

        /// <summary>Encomenda presencial, com visita e instalação (HTML: NV.cidade); as demais vêm por carta.</summary>
        bool IsCityOrder(string orderId);

        /// <summary>Termos de pagamento (M2: moedas, nível, sujas, parcial).</summary>
        OrderTerms Terms(string orderId);

        /// <summary>Prestígio que a entrega rende (M2.prestigio).</summary>
        int PrestigeReward(string orderId);

        /// <summary>Corte da encomenda (M2.corte: classico, radial, chumbo, estrutura).</summary>
        string Cut(string orderId);

        /// <summary>Tamanho nominal em peças (M2.tamanho).</summary>
        int NominalSize(string orderId);

        /// <summary>Vidro necessário por família (NV.vidNeed).</summary>
        GlassAmounts GlassNeed(string orderId);

        /// <summary>Limiares de prestígio dos títulos, em ordem (f2.titulos[].pontos).</summary>
        IReadOnlyList<int> TitleThresholds { get; }

        /// <summary>As batidas da agenda (HTML: NV.AGENDA).</summary>
        IReadOnlyList<AgendaBeat> Agenda { get; }
    }
}
