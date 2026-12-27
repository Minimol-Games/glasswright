using System;
using Glasswright.Core.Flow;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // B16 · o bilhete da Ada sobre "A casa faz", na 2ª visita, medição ou instalação (HTML: NV.rep).
    public sealed partial class HouseBootstrap
    {
        [Header("Bilhete da Ada (B16)")]
        [Tooltip("Os textos do bilhete, na ordem do CraftNoteText.")]
        [SerializeField] private LocalizedString[] _craftNoteTexts = new LocalizedString[0];

        [Tooltip("Segundos entre acabar a etapa e o bilhete (HTML: Bt(4, …)).")]
        [SerializeField] private float _craftNoteDelay = 4;

        // O bilhete só conta como lido quando aparece: sair do jogo durante a espera não o perde. Com a casa ocupada ele
        // fica para a próxima vez que a etapa acabar, como no HTML.
        private async void LeaveCraftNote(CraftStage stage)
        {
            CraftFlow.NoteDeferred(State, stage);
            try
            {
                await Awaitable.WaitForSecondsAsync(_craftNoteDelay, destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (BenchOpen || !HouseIsFree() || _confirm == null || _confirm.Shown || !CraftFlow.Repeat(State, stage)) return;
            _confirmLayer ??= Owner.Open(InputLayer.Confirm);
            _confirm.Closed -= OnConfirmClosed;
            _confirm.Closed += OnConfirmClosed;
            var text = stage switch
            {
                CraftStage.Visit => CraftNoteText.Visit,
                CraftStage.Measure => CraftNoteText.Measure,
                _ => CraftNoteText.Install,
            };
            _confirm.Show(CraftNote(text), CraftNote(CraftNoteText.OpenOptions), OpenOptions, CraftNote(CraftNoteText.Close), null);
        }

        private string CraftNote(CraftNoteText text) => At(_craftNoteTexts, (int)text);
    }
}
