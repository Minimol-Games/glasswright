using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// E04 · o catálogo de discos aberto: a página, o disco escolhido, o cupom (que se perde ao fechar) e o gabinete ao
    /// lado, com o disco da casa na última divisória. HTML: SCR.discos.
    /// </summary>
    public sealed class RecordCatalogue
    {
        /// <summary>Discos por página (HTML: pgAt).</summary>
        public const int PageSize = 6;

        // HTML: a divisória para onde a seta para cima leva quem sai do disco da casa.
        private const int AboveTheHouseRecord = 9;

        private readonly GameState _state;
        private readonly IGameContent _content;
        private readonly List<string> _coupon = new List<string>();

        /// <summary>
        /// Abre no disco pedido, se a demo o vende; senão, no primeiro à venda que a oficina não tem nem pediu; senão, no
        /// N.º 1 (HTML: open).
        /// </summary>
        public RecordCatalogue(GameState state, IGameContent content, string recordId = null)
        {
            _state = state;
            _content = content;
            RecordsFlow.Init(state);
            Records = content.Records.Where(id => id != RecordsFlow.HouseRecord).ToArray();
            Selected = recordId != null && Records.Contains(recordId) && content.RecordForSale(recordId) ? recordId
                : Records.FirstOrDefault(id => StateOf(id) == CatalogueRecordState.ForSale) ?? Records[0];
        }

        /// <summary>Os discos do catálogo, do N.º 1 ao 12.</summary>
        public IReadOnlyList<string> Records { get; }

        public string Selected { get; private set; }

        public int Page => IndexOf(Selected) / PageSize;

        public int PageCount => (Records.Count + PageSize - 1) / PageSize;

        /// <summary>O foco está no gabinete, e não no catálogo.</summary>
        public bool OnCabinet { get; private set; }

        /// <summary>A divisória no foco; a última é a do disco da casa.</summary>
        public int CabinetIndex { get; private set; }

        public IReadOnlyList<string> Coupon => _coupon;

        public int Total => _coupon.Sum(_content.RecordPrice);

        /// <summary>Quanto falta na lata para o cupom, ou 0.</summary>
        public int Missing => Math.Max(0, Total - _state.Coins);

        public bool CouponIsFull => _coupon.Count >= RecordsFlow.MaxPerOrder;

        public bool CanPost => _coupon.Count > 0 && Missing == 0;

        /// <summary>O dia em que chega um cupom posto hoje.</summary>
        public int ArrivalDay => RecordsFlow.ArrivalDay(_state, _content, _state.Day);

        /// <summary>O canhoto na tela, ou null.</summary>
        public CouponReceipt Receipt { get; private set; }

        public bool HasLeft { get; private set; }

        public CatalogueRecordState StateOf(string recordId) => RecordCabinet.Slot(_state, _content, recordId) switch
        {
            RecordSlotKind.Owned => CatalogueRecordState.Owned,
            RecordSlotKind.OnTheWay => CatalogueRecordState.OnTheWay,
            RecordSlotKind.NotInDemo => CatalogueRecordState.NotInDemo,
            _ => _coupon.Contains(recordId) ? CatalogueRecordState.OnCoupon : CatalogueRecordState.ForSale,
        };

        /// <summary>O disco de uma divisória.</summary>
        public string RecordAt(int cabinetIndex) =>
            cabinetIndex < Records.Count ? Records[cabinetIndex] : RecordsFlow.HouseRecord;

        public void Press(CatalogueKey key)
        {
            if (HasLeft) return;
            if (Receipt != null)
            {
                if (key is CatalogueKey.Confirm or CatalogueKey.Play or CatalogueKey.Back) KeepReceipt();
                return;
            }
            switch (key)
            {
                case CatalogueKey.Back:
                    HasLeft = true;
                    break;
                case CatalogueKey.SwitchZone:
                    OnCabinet = !OnCabinet;
                    break;
                case CatalogueKey.Post:
                    Post();
                    break;
                default:
                    if (OnCabinet) PressOnCabinet(key);
                    else PressOnCatalogue(key);
                    break;
            }
        }

        public void Select(string recordId)
        {
            if (Receipt != null || recordId == Selected || !Records.Contains(recordId)) return;
            Selected = recordId;
            OnCabinet = false;
        }

        /// <summary>Vira a página, na mesma linha (HTML: pagina).</summary>
        public void TurnTo(int page)
        {
            if (Receipt != null || page == Page || page < 0 || page >= PageCount) return;
            Selected = Records[Math.Min(Records.Count - 1, IndexOf(Selected) % PageSize + page * PageSize)];
            OnCabinet = false;
        }

        /// <summary>Anota o disco escolhido no cupom, ou o risca se já estava lá (HTML: anotar).</summary>
        public void Note()
        {
            if (Receipt != null) return;
            switch (StateOf(Selected))
            {
                case CatalogueRecordState.OnCoupon:
                    _coupon.Remove(Selected);
                    break;
                case CatalogueRecordState.ForSale when !CouponIsFull:
                    _coupon.Add(Selected);
                    break;
            }
        }

        public void CrossOut(string recordId)
        {
            if (Receipt == null) _coupon.Remove(recordId);
        }

        /// <summary>Envia o cupom: paga da lata e os discos ficam a caminho (HTML: post).</summary>
        public void Post()
        {
            if (Receipt != null || !CanPost) return;
            var receipt = new CouponReceipt(_coupon.ToArray(), Total, ArrivalDay);
            if (RecordsFlow.Order(_state, _content, _coupon) != RecordOrderResult.Ordered) return;
            _coupon.Clear();
            Receipt = receipt;
        }

        public void KeepReceipt() => Receipt = null;

        /// <summary>Põe um disco da oficina para tocar (HTML: tocar).</summary>
        public void Play(string recordId)
        {
            if (Receipt == null) GramophoneFlow.Play(_state, recordId);
        }

        private void PressOnCabinet(CatalogueKey key)
        {
            var house = Records.Count;
            switch (key)
            {
                case CatalogueKey.Right:
                    CabinetIndex = Math.Min(house, CabinetIndex + 1);
                    break;
                case CatalogueKey.Left:
                    CabinetIndex = Math.Max(0, CabinetIndex - 1);
                    break;
                case CatalogueKey.Down:
                    CabinetIndex = CabinetIndex < PageSize ? CabinetIndex + PageSize : house;
                    break;
                case CatalogueKey.Up:
                    CabinetIndex = CabinetIndex == house ? AboveTheHouseRecord : Math.Max(0, CabinetIndex - PageSize);
                    break;
                case CatalogueKey.Confirm:
                case CatalogueKey.Play:
                    Play(RecordAt(CabinetIndex));
                    break;
            }
        }

        private void PressOnCatalogue(CatalogueKey key)
        {
            switch (key)
            {
                case CatalogueKey.Down:
                    Select(Records[Math.Min(Records.Count - 1, IndexOf(Selected) + 1)]);
                    break;
                case CatalogueKey.Up:
                    Select(Records[Math.Max(0, IndexOf(Selected) - 1)]);
                    break;
                case CatalogueKey.Left:
                    TurnTo(Page - 1);
                    break;
                case CatalogueKey.Right:
                    TurnTo(Page + 1);
                    break;
                case CatalogueKey.Confirm:
                    Note();
                    break;
            }
        }

        private int IndexOf(string recordId)
        {
            for (var i = 0; i < Records.Count; i++)
                if (Records[i] == recordId) return i;
            return 0;
        }
    }
}
