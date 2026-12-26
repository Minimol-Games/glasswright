using Glasswright.Core.Flow;
using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // D01/B09 · a prancha da galeria na mesa da oficina: abre a bancada livre, guarda o andamento e, com o vitral pronto, pergunta
    // se ele vai ao caixote (HTML: NV.galStation, NV.galMesa, NV.galDone, NV.galCartao).
    public sealed partial class HouseBootstrap
    {
        private const string YardDoorStation = "patio";

        [Header("Prancha da galeria na mesa (D01, B09)")]
        [Tooltip("Os textos, na ordem do GalleryTableText.")]
        [SerializeField] private LocalizedString[] _galleryTableTexts = new LocalizedString[0];

        /// <summary>A prancha da galeria aberta na bancada, ou null (HTML: GW.allow === "gal").</summary>
        internal GalleryBoard BenchBoard { get; private set; }

        // HTML: NV.galStation com o NV.galCede: a encomenda em produção tira a prancha da mesa e a estação segue com ela.
        private bool TryGalleryTable(Hotspot h)
        {
            if (State.ActiveBoard == null || Navigation.Current != RoomIds.Workshop ||
                _house.Current.StationId(h) != TableStation) return false;
            if (!GalleryFlow.OrderTakesTheTable(State))
            {
                OpenGalleryTable();
                return true;
            }
            if (State.ActiveBoard.Stage != BoardStage.Card) return false;
            GalleryFlow.ReturnToFolder(State);
            ShowPlain(GalleryTable(GalleryTableText.OrderFirst, ClientNames.First(OrderClient(State.CurrentOrder))));
            return true;
        }

        /// <summary>A mesa da prancha: a bancada, o cartão do vitral pronto ou a legenda do caixote (HTML: NV.galMesa).</summary>
        internal void OpenGalleryTable()
        {
            var board = State.ActiveBoard;
            if (board == null) return;
            if (board.Stage == BoardStage.Built) AskWhereThePanelGoes();
            else if (board.Stage == BoardStage.Crate) ShowPlain(GalleryTable(GalleryTableText.InTheCrate));
            else OpenBenchOn(null, board);
        }

        // HTML: NV.galCartao: o painel vendido segue para o caixote; o repetido volta à pasta ou fica na mesa.
        private void AskWhereThePanelGoes()
        {
            if (_confirm == null || _confirm.Shown) return;
            _confirmLayer ??= Owner.Open(InputLayer.Confirm);
            _confirm.Closed -= OnConfirmClosed;
            _confirm.Closed += OnConfirmClosed;
            if (State.ActiveBoard.Value > 0)
                _confirm.Show(GalleryTable(GalleryTableText.Built), GalleryTable(GalleryTableText.ToTheCrate),
                    () => GoToTheStation(RoomIds.Yard, CrateStation), GalleryTable(GalleryTableText.Later), LeaveThePanel, true);
            else
                _confirm.Show(GalleryTable(GalleryTableText.AlreadyInBath), GalleryTable(GalleryTableText.PutAway), () =>
                {
                    GalleryFlow.ReturnToFolder(State);
                    ShowPlain(GalleryTable(GalleryTableText.BackInTheFolder));
                }, GalleryTable(GalleryTableText.LeaveOnTheTable), null, true);
        }

        private void LeaveThePanel()
        {
            GoToTheStation(RoomIds.Workshop, YardDoorStation);
            ShowPlain(GalleryTable(GalleryTableText.LaterCaption));
        }

        private string GalleryTable(GalleryTableText text, params object[] args) => At(_galleryTableTexts, (int)text, args);
    }
}
