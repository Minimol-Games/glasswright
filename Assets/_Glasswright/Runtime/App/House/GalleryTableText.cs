namespace Glasswright.App.House
{
    /// <summary>Os textos da prancha da galeria na mesa, na ordem do campo do Inspector (D01, B09; HTML: NV.galMesa, NV.galCartao).</summary>
    internal enum GalleryTableText
    {
        /// <summary>O cabeçalho da bancada (HTML: __gwGalHdr).</summary>
        Header,

        /// <summary>O vitral da prancha acabou.</summary>
        Built,

        /// <summary>Vai ao pátio.</summary>
        ToTheCrate,

        /// <summary>Fica para depois.</summary>
        Later,

        /// <summary>A legenda de quem deixa para depois.</summary>
        LaterCaption,

        /// <summary>O vitral repetido, que não paga.</summary>
        AlreadyInBath,

        /// <summary>O painel repetido volta à pasta.</summary>
        PutAway,

        /// <summary>O painel repetido fica na mesa.</summary>
        LeaveOnTheTable,

        /// <summary>A legenda do desenho devolvido.</summary>
        BackInTheFolder,

        /// <summary>A encomenda em produção tira a prancha da mesa; {0} é o cliente.</summary>
        OrderFirst,

        /// <summary>A prancha da mesa já está no caixote.</summary>
        InTheCrate,
    }
}
