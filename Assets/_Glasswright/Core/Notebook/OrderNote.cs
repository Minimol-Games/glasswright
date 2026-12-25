namespace Glasswright.Core.Notebook
{
    /// <summary>O bilhete amarelo na página de uma encomenda (HTML: SCR.cad pgEnc).</summary>
    public enum OrderNote
    {
        /// <summary>Entregue: no lugar do bilhete vem o recibo.</summary>
        None,

        /// <summary>"Agora": o passo de agora é desta encomenda.</summary>
        Now,

        /// <summary>"Passo desta encomenda": a carta guardada, com o passo de agora noutra coisa.</summary>
        OwnStep,

        /// <summary>"Na fila": a carta ainda está no correio.</summary>
        LetterInMail,

        /// <summary>"Na fila": espera a encomenda em andamento.</summary>
        Waiting,
    }
}
