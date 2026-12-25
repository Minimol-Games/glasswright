using System.Collections.Generic;
using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>A folha da encomenda escolhida, já na língua do jogador (HTML: SCR.cad pgEnc, o lado direito).</summary>
    public sealed class NotebookOrderSheet
    {
        public string Caption { get; set; }
        public string Title { get; set; }
        public string Size { get; set; }
        public string Pay { get; set; }
        public List<NotebookStepMark> Steps { get; } = new List<NotebookStepMark>();

        /// <summary>O contorno do vão, nas unidades de <see cref="WindowSize"/>, com y para baixo.</summary>
        public Vector2[] Silhouette { get; set; }

        public Vector2 WindowSize { get; set; }

        /// <summary>A pintura do vitral entregue; null desenha o vão vazio.</summary>
        public Texture Picture { get; set; }

        // ---------- entregue ----------

        /// <summary>"Entregue · 4 de abril"; null quando a encomenda está aberta.</summary>
        public string Delivered { get; set; }

        public string ReceiptHeading { get; set; }

        /// <summary>"Recebido de …", com <see cref="ReceiptAmount"/>; null sem recibo.</summary>
        public string ReceiptFrom { get; set; }

        public string ReceiptAmount { get; set; }

        /// <summary>As partes do pagamento, ou por onde vem o vale.</summary>
        public string ReceiptNote { get; set; }

        // ---------- o bilhete do passo ----------
        public string NoteHeading { get; set; }
        public string Step { get; set; }
        public string Where { get; set; }

        /// <summary>O botão do passo; null mostra <see cref="Detail"/>.</summary>
        public string Button { get; set; }

        public string Detail { get; set; }

        /// <summary>A lista de vidro, ou null.</summary>
        public NotebookGlassSlip Glass { get; set; }

        /// <summary>"Ir à Glass Co.", ou null.</summary>
        public string ShopButton { get; set; }
    }
}
