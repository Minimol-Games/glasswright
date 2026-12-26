using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>Tudo o que o catálogo de discos mostra, já traduzido (E04; HTML: SCR.discos draw).</summary>
    public sealed class CataloguePage
    {
        public string Close;
        public string Title;
        public string Subtitle;
        public string Coins;
        public string CoinsUnit;
        public string InTheTin;

        // ---------- o gramofone e o gabinete ----------

        public string NowPlaying;
        public bool Stopped;

        /// <summary>A cor do rótulo do disco no prato.</summary>
        public Color Platter;

        public string CabinetHeading;
        public string CabinetNote;
        public readonly List<CatalogueSlot> Slots = new List<CatalogueSlot>();

        // ---------- a página da esquerda ----------

        public string CoverHeading;
        public string CoverTitle;
        public string CoverLine;
        public readonly List<CatalogueRow> Rows = new List<CatalogueRow>();
        public string PageFoot;
        public int PageIndex;
        public int PageCount;

        // ---------- o disco escolhido ----------

        public string RecordLabel;
        public string RecordTitle;
        public string RecordPlayers;
        public string RecordDescription;
        public string RecordCover;
        public Color RecordColor;

        /// <summary>O carimbo e a legenda de quem não está à venda, ou null.</summary>
        public CatalogueStamp RecordStamp;

        public string RecordNote;

        /// <summary>A etiqueta do disco a caminho, ou null.</summary>
        public string TagWhen;

        public string TagVia;
        public string TagNote;

        /// <summary>O botão de anotar ou riscar, ou null.</summary>
        public string NoteButton;

        public bool NoteEnabled;
        public bool NoteCrossesOff;

        // ---------- o cupom ----------

        public string CouponHeading;
        public string CouponHow;
        public string CouponEmpty;
        public readonly List<CatalogueCouponLine> Coupon = new List<CatalogueCouponLine>();
        public string Sum;
        public string Tin;
        public string Stays;
        public bool Short;
        public string Send;
        public bool SendEnabled;
        public string SendNote;

        /// <summary>O atalho para a pasta de Bath, ou null.</summary>
        public string GalleryButton;

        // ---------- o canhoto ----------

        /// <summary>O carimbo do canhoto, ou null sem ele.</summary>
        public string ReceiptStamp;

        public string ReceiptTitle;
        public string ReceiptBody;
        public string ReceiptWhen;
        public string ReceiptButton;

        /// <summary>As teclas e o que cada grupo faz.</summary>
        public readonly List<KeyValuePair<string[], string>> Hints = new List<KeyValuePair<string[], string>>();
    }
}
