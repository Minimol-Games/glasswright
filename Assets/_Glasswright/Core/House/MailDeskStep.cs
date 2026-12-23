namespace Glasswright.Core.House
{
    /// <summary>Em que ponto está a mesa do correio. HTML: correio n.sub.</summary>
    public enum MailDeskStep
    {
        /// <summary>Nada no centro ainda (n.sub = 0): a tela acabou de abrir ou um item acabou de sair.</summary>
        Waiting,

        /// <summary>O item está no centro com a ferramenta posta, esperando o gesto que abre (n.sub = 1).</summary>
        Ready,

        /// <summary>A carta aberta, para ler e guardar (n.sub = 2).</summary>
        Open,

        /// <summary>A mesa vazia: o correio do dia foi lido (n.sub = 3).</summary>
        Done,
    }
}
