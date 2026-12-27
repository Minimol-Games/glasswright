using System;
using Glasswright.Core.Characters;
using Glasswright.Core.Flow;
using Glasswright.Core.House;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // A12, B17, C06 · o que a casa vigia sozinha: as travas, quem ficou sem vidro e sem xelins, o ócio e os lençóis do dia 2
    // (HTML: NV.vigia, NV.vidCheckStuck, NV.ocioT e o bilheteLencois).
    public sealed partial class HouseBootstrap
    {
        [Header("Redes de segurança (A12, B17)")]
        [Tooltip("O bilhete da Ada para quem ficou sem vidro e sem xelins (GWt 5c491a3d, ada.semVidro).")]
        [SerializeField] private LocalizedString _adaNoGlass;

        [Tooltip("O bilhete do Sr. Hale com o vidro fiado (GWt dd57f30b).")]
        [SerializeField] private LocalizedString _haleOnCredit;

        [Tooltip("O Sr. Tobin entrega a carta da Sra. Pembroke (GWt 15eda371).")]
        [SerializeField] private LocalizedString _tobinPembroke;

        [Tooltip("A sugestão da 1ª manhã livre (GWt 0afd9e5f).")]
        [SerializeField] private LocalizedString _idleFreeMorning;

        [Tooltip("O lembrete de nada pendente (GWt f4d209ee).")]
        [SerializeField] private LocalizedString _idleNothingPending;

        [Tooltip("O bilhete da Ada preso no lençol, no dia 2 (GWt 3b9dbfc2).")]
        [SerializeField] private LocalizedString _sheetsNote;

        [Tooltip("Segundos da manhã do dia 2 até o bilhete do lençol (HTML: Bt(7)).")]
        [SerializeField] private float _sheetsNoteDelay = 7;

        [Tooltip("Segundos depois de guardar uma carta sem vidro até a Ada apontar a galeria (HTML: Bt(4.5)).")]
        [SerializeField] private float _noGlassDelay = 4.5f;

        [Tooltip("O mesmo na carta da E03, que antes traz outro bilhete da Ada (HTML: Bt(12)).")]
        [SerializeField] private float _noGlassDelayE03 = 12;

        private readonly LockWatch _lockWatch = new LockWatch();
        private readonly IdleWatch _idleWatch = new IdleWatch();
        private float _lockClock;
        private float _idleClock;

        private void UpdateWatches()
        {
            if (State == null) return;
            var free = HouseIsFree();
            _lockClock += Time.unscaledDeltaTime;
            if (_lockClock >= LockWatch.Interval)
            {
                _lockClock = 0;
                if (_lockWatch.Tick(State, _content, !free) is { } repair)
                {
                    Debug.LogWarning($"Trava reparada: {string.Join(", ", repair.Repaired)}");
                    ShowRepair(repair);
                }
            }
            _idleClock += Time.unscaledDeltaTime;
            if (_idleClock < 1) return;
            _idleClock = 0;
            // HTML: com texto na tela (GWLE.ativo) o ócio não conta.
            var reminder = _idleWatch.Tick(State, _content, !free || Reading.Active != null);
            if (reminder == IdleReminder.FreeMorning) ShowPlain(Text(_idleFreeMorning));
            else if (reminder == IdleReminder.NothingPending) ShowPlain(Text(_idleNothingPending));
        }

        private void ShowRepair(RepairResult repair)
        {
            RefreshMarker();
            if (repair.PembrokeLetter) TobinBringsTheLetter("");
            else if (repair.GlassOnCredit) ShowPlain(Text(_haleOnCredit));
        }

        /// <summary>
        /// Quem ficou sem vidro e sem xelins recebe o bilhete da Ada e, se a galeria ainda estava fechada, a carta da
        /// Sra. Pembroke pela mão do Sr. Tobin. HTML: NV.vidCheckStuck.
        /// </summary>
        private bool HelpWithoutGlass()
        {
            if (!GlassSafety.IsStuck(State, _content)) return false;
            var note = Format(_adaNote, Text(_adaNoGlass));
            if (GlassSafety.UnlockGallery(State)) TobinBringsTheLetter(note);
            else ShowPlain(note);
            RefreshMarker();
            return true;
        }

        // Na porta da loja ou no pátio ele aparece; na oficina e na mesa do correio, só a fala dele, na legenda.
        private void TobinBringsTheLetter(string note)
        {
            void Then()
            {
                if (note.Length > 0) ShowPlain(note);
            }

            if (DoorIsFree()) AtTheDoor(CharacterId.Tobin, Quoted(_tobinPembroke), Then);
            else if (Navigation.Current == RoomIds.Yard && HouseIsFree()) TobinSays(Quoted(_tobinPembroke), last: true, Then);
            else ShowPlain(note.Length > 0 ? Quoted(_tobinPembroke) + "<br>" + note : Quoted(_tobinPembroke));
        }

        // HTML: Bt(it.eid === "E03" ? 12 : 4.5, () => NV.vidCheckStuck()), ao guardar uma carta com outra em andamento.
        private async Awaitable HelpWithoutGlassLater(string orderId)
        {
            if (!await Waited(orderId == "E03" ? _noGlassDelayE03 : _noGlassDelay)) return;
            if (!BenchOpen) HelpWithoutGlass();
        }

        private async Awaitable SheetsNoteLater()
        {
            if (!DustSheets.TakeNote(State) || !await Waited(_sheetsNoteDelay)) return;
            if (!BenchOpen && HouseIsFree()) ShowPlain(Text(_sheetsNote));
        }

        private async Awaitable<bool> Waited(float seconds)
        {
            try
            {
                await Awaitable.WaitForSecondsAsync(seconds, destroyCancellationToken);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }
    }
}
