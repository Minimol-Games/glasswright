namespace Glasswright.Core.House
{
    /// <summary>
    /// O que o botão da carta aberta faz, e o verbo que mostra. HTML: correio rt verb (d6a92990 "Ler e guardar",
    /// carta.btnAceitar 901e43b2, carta.btnGuardar 08219aca, 0a1dfb46 "Guardar na parede").
    /// </summary>
    public enum MailKeepAction
    {
        /// <summary>Ler e guardar no caderno: a carta da Ada e as cartas avulsas.</summary>
        ReadAndKeep,

        /// <summary>Aceitar a encomenda: nenhuma outra em produção.</summary>
        AcceptOrder,

        /// <summary>Guardar a encomenda no quadro: já há uma em produção.</summary>
        GuardOrder,

        /// <summary>Guardar o agradecimento na parede de memórias.</summary>
        PutOnTheWall,
    }
}
