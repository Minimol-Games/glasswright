using System;
using Glasswright.Core.Bench.Table;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · o trilho de montes da mesa (HTML: dr, .t06-band.t06-trilho): a lista dos montes, o monte aberto com a
    /// grade das peças, o menu do monte e o renomear. Implementado pela view da UI; a bancada diz o que mostrar, faz
    /// os pedidos (<see cref="Command"/>) e pergunta onde cai o que está na mão.
    /// </summary>
    public interface IBenchPiles
    {
        /// <summary>Um botão, o menu, o renomear ou o arrasto de um monte sobre outro (HTML: os handlers de dr).</summary>
        event Action<PileCommand> Command;

        /// <summary>
        /// Uma peça da grade foi pega: o índice dela na mesa, o pixel da janela (y para cima) e se veio do cursor do
        /// gamepad (HTML: e.pegar, ou clicarPeca pelo teclado).
        /// </summary>
        event Action<int, Vector2, bool> PieceTaken;

        /// <summary>O trilho está à vista (HTML: visivel).</summary>
        bool Visible { get; }

        /// <summary>
        /// O menu, o renomear ou o diálogo das sugestões está aberto: a mesa não deve ler o teclado (HTML: ocupado).
        /// </summary>
        bool Busy { get; }

        /// <summary>Mostra o trilho com estes montes; null esconde e fecha o menu (HTML: mostrar e montar).</summary>
        void Show(PilesPanel panel);

        /// <summary>
        /// Os montes como estão, a cada quadro, mesmo com o trilho escondido: o menu do tapete e os nomes nas abas usam
        /// estes (HTML: a.montes, que o menu do tapete lê com o trilho fechado).
        /// </summary>
        void Remember(PilesPanel panel);

        /// <summary>O pixel da janela (y para cima) está sobre o trilho ou o menu.</summary>
        bool IsOver(Vector2 screenPixel);

        /// <summary>Onde cairia o que está na mão com o ponteiro neste pixel (HTML: alvoSob).</summary>
        PileDropTarget TargetAt(Vector2 screenPixel);

        /// <summary>Acende o alvo sob a peça na mão; None apaga (HTML: marcarAlvo).</summary>
        void MarkTarget(PileDropTarget target);

        /// <summary>
        /// Abre o menu do tapete do monte no pixel da janela (y para cima), depois de um clique na aba (HTML:
        /// abrirMenuTapete).
        /// </summary>
        void OpenMatMenu(string pileId, Vector2 screenPixel);

        /// <summary>
        /// Abre o diálogo "Sugerir montes" com estes grupos; a view marca e desmarca neles e pede
        /// <see cref="PileCommandKind.CreateSuggested"/>. Null fecha (HTML: a1 e fechar).
        /// </summary>
        void ShowSuggestions(PileSuggestions suggestions);

        /// <summary>O diálogo das sugestões está aberto.</summary>
        bool SuggestionsOpen { get; }

        /// <summary>
        /// O grupo sob o ponteiro ou com o foco no diálogo, cujas peças a mesa contorna em dourado (HTML: b, a prévia);
        /// null sem prévia.
        /// </summary>
        PileSuggestionGroup SuggestionPreview { get; }
    }
}
