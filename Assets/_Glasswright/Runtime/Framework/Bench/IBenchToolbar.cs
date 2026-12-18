using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Bench.Tools;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D08 · a barra de ferramentas da mesa, o "? Estojo" e a faixa "Ver só… / Ver todas" (HTML: R1, .t06-ferr,
    /// gw103_estojo, .t06-verso). Implementada pela view da UI; a bancada a recebe no Inspector, diz o que mostrar e
    /// faz a ferramenta que o jogador apertou. Também desenha a seleção de peças e a barra dela (.t06-selbar).
    /// </summary>
    public interface IBenchToolbar
    {
        /// <summary>Um botão (sem tranca) foi apertado (HTML: o click do botão).</summary>
        event Action<BenchTool> ToolClicked;

        /// <summary>O "Ver todas" da faixa do filtro (HTML: #t06-ver-todas).</summary>
        event Action ShowAll;

        /// <summary>O Estojo está aberto (a mesa não deve receber o aperto).</summary>
        bool KitOpen { get; }

        /// <summary>Mostra a barra com estes botões e o Estojo com estas linhas; null esconde (HTML: R1).</summary>
        void Show(IReadOnlyList<ToolbarButton> buttons, IReadOnlyList<KitRow> kit);

        /// <summary>
        /// O estado da mesa que a barra mostra: os botões apertados (HTML: N1, aria-pressed) e o filtro na faixa
        /// (HTML: u2, só na montagem).
        /// </summary>
        void SetState(IReadOnlyCollection<BenchTool> pressed, TableFilter filter);

        /// <summary>Um botão da barra da seleção foi apertado (HTML: .t06-selbar).</summary>
        event Action<SelectionCommand> SelectionCommand;

        /// <summary>
        /// D08 · desenha a seleção e mostra ou esconde a barra dela (HTML: o desenho de G, t2 e selecao, e as); null
        /// apaga tudo.
        /// </summary>
        void SetSelection(SelectionMarks marks);

        /// <summary>
        /// D08 · mostra a referência no canto (HTML: gwRCr e C5); null esconde. A legenda do canto aperta a
        /// ferramenta (<see cref="ToolClicked"/> com <see cref="BenchTool.Reference"/>).
        /// </summary>
        void SetReference(ReferenceCard card);

        /// <summary>D10 · mostra o bilhete da Ada que apresenta uma ferramenta (HTML: ftxA_mostrarTag); null tira.</summary>
        void SetAdaNote(AdaNote note);

        /// <summary>D10 · os botões destacados como novos (HTML: a classe nova de R1).</summary>
        void SetNewTools(IReadOnlyCollection<BenchTool> tools);

        /// <summary>D10 · o objetivo do tutorial de 3 peças no alto da mesa (HTML: X4, na, is).</summary>
        void SetObjective(bool shown);

        /// <summary>
        /// D10 · um texto que aparece por <paramref name="seconds"/> s sobre a mesa, centrado no ponto em px da tela de
        /// 1920 × 1080 (HTML: ftx_flutua; o "Isso." da primeira peça).
        /// </summary>
        void Float(string key, Vector2 point, float seconds);

        /// <summary>O pixel da janela (y para cima) está sobre a barra, a dica, a faixa, o Estojo ou o cartão da referência.</summary>
        bool IsOver(Vector2 screenPixel);
    }
}
