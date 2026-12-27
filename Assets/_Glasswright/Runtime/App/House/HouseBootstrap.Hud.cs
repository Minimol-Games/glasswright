using Glasswright.Core.Calendar;
using Glasswright.Core.House;
using Glasswright.Core.Notebook;
using Glasswright.Framework.Input;
using Glasswright.UI.Hud;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // E10 · o prego "a caminho" (HTML: GWL8prego) e o cartão do próximo passo depois da mesa (NV.nextStep).
    public sealed partial class HouseBootstrap
    {
        // HTML: setInterval(GWL8prego, 900).
        private const float NailSeconds = 0.9f;

        [Header("Prego e próximo passo (E10)")]
        [SerializeField] private HudNailView _nail;

        [Tooltip("As etiquetas do prego, na ordem do NailText.")]
        [SerializeField] private LocalizedString[] _nailTexts = new LocalizedString[0];

        [Tooltip("O cartão do vitral montado, na ordem do TableDoneText.")]
        [SerializeField] private LocalizedString[] _tableDoneTexts = new LocalizedString[0];

        private float _nailAt;

        /// <summary>O prego do HUD (para os testes).</summary>
        internal HudNailView Nail => _nail;

        private void SyncNail()
        {
            if (_nail == null || State == null) return;
            if (Time.unscaledTime >= _nailAt)
            {
                _nailAt = Time.unscaledTime + NailSeconds;
                var tags = HudRules.Nail(State);
                var texts = new string[tags.Count];
                var arrived = new bool[tags.Count];
                for (var i = 0; i < tags.Count; i++)
                {
                    texts[i] = WeekendWording.Apply(At(_nailTexts, (int)NailTextOf(tags[i]), ShortDate(tags[i].Day)), Language, State.Day);
                    arrived[i] = tags[i].Arrived;
                }
                _nail.Write(texts, arrived);
            }
            // HTML: só nos cômodos (ie.scene === "A"), depois da primeira encomenda aceita.
            _nail.SetShown(Navigation.Screen == null && !HudRules.Early(State));
        }

        private static NailText NailTextOf(ArrivalTag tag) => tag.Kind switch
        {
            ArrivingKind.Glass => tag.Arrived ? NailText.GlassInTheYard : NailText.GlassTomorrow,
            ArrivingKind.Package => tag.Arrived ? NailText.ParcelInThePost : NailText.ParcelTomorrow,
            ArrivingKind.Record => tag.Arrived ? NailText.RecordInThePost : NailText.RecordOnTheDay,
            _ => NailText.PaymentTomorrow,
        };

        // HTML: NV.nextStep: "Vitral montado", levar ao caixote ou deixar para depois; Esc deixa para depois.
        private void AskForTheCrate()
        {
            if (_confirm == null || _confirm.Shown) return;
            _confirmLayer ??= Owner.Open(InputLayer.Confirm);
            _confirm.Closed -= OnConfirmClosed;
            _confirm.Closed += OnConfirmClosed;
            _confirm.Show(TableDone(TableDoneText.Title), TableDone(TableDoneText.ToTheCrate), CarryPanelsToYard,
                TableDone(TableDoneText.Later), LeaveTheOrderPanels, true);
        }

        // HTML: NV.nextLater: os painéis seguem na mesa e a porta do pátio fica apontada.
        private void LeaveTheOrderPanels()
        {
            GoToTheStation(RoomIds.Workshop, YardDoorStation);
            ShowPlain(TableDone(TableDoneText.LaterCaption));
        }

        private string TableDone(TableDoneText text) => At(_tableDoneTexts, (int)text);
    }
}
