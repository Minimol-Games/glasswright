namespace Glasswright.Core.State
{
    /// <summary>Em que ponto está a prancha da galeria (HTML: de.gal.estado).</summary>
    public enum BoardStage
    {
        /// <summary>"cartao": o cartão do desenho está na mesa (ou na estante), esperando a bancada.</summary>
        Card,

        /// <summary>"montado": o painel ficou pronto na mesa.</summary>
        Built,

        /// <summary>"caixote": embalado no pátio, esperando a charrete para Bath.</summary>
        Crate,
    }
}
