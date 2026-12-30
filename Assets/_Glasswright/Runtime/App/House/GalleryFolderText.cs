namespace Glasswright.App.House
{
    /// <summary>E09 · os textos da pasta da galeria, na ordem do campo do Inspector.</summary>
    internal enum GalleryFolderText
    {
        /// <summary>O carimbo sob o mostruário; {0} é quantos só existem no jogo completo.</summary>
        CutsStamp,

        /// <summary>HTML: livre.titulo.</summary>
        Title,

        /// <summary>HTML: livre.sub.</summary>
        Subtitle,

        /// <summary>O bilhete da Ada, no 1º dia.</summary>
        AdasNote,

        /// <summary>O desenho ainda não foi para Bath.</summary>
        NewToBath,

        /// <summary>Uma combinação vendida.</summary>
        OneInBath,

        /// <summary>{0} combinações vendidas.</summary>
        ManyInBath,

        /// <summary>O rótulo do mostruário; {0} é quantos estão abertos.</summary>
        Cuts,

        /// <summary>A linha ao pé do carimbo.</summary>
        CutsNote,

        /// <summary>O corte {0} abre com a encomenda que o ensina.</summary>
        CutTaught,

        /// <summary>O corte {0} não está na demo.</summary>
        CutFullGame,

        /// <summary>O rótulo dos tamanhos.</summary>
        Size,

        /// <summary>O rótulo dos tamanhos gigantes.</summary>
        Giants,

        /// <summary>O tamanho {0} abre com a próxima venda.</summary>
        SizeOneSale,

        /// <summary>O tamanho {0} abre com mais {1} vendas.</summary>
        SizeSales,

        /// <summary>O tamanho {0} não está na demo.</summary>
        SizeFullGame,

        /// <summary>O corte de tamanho único (HTML: t07.fixo).</summary>
        FixedSize,

        /// <summary>O preço no tamanho.</summary>
        Price,

        /// <summary>O preço da combinação já vendida.</summary>
        CopyPrice,

        /// <summary>HTML: linha_paga.</summary>
        Pays,

        /// <summary>HTML: linha_estreia.</summary>
        Premiere,

        /// <summary>Quanto o corte acrescenta (HTML: linha_corte).</summary>
        CutBonus,

        /// <summary>A combinação já foi vendida.</summary>
        Copy,

        /// <summary>Não cabe outra prancha.</summary>
        RackFull,

        /// <summary>{0} é o nome do tamanho da janela e {1} a área.</summary>
        Glass,

        /// <summary>O vidro está na estante.</summary>
        GlassEnough,

        /// <summary>Falta {0}, e só a loja vende.</summary>
        GlassBuy,

        /// <summary>Falta {0}, que custa {1}; na lata há {2}.</summary>
        GlassExpensive,

        /// <summary>Falta {0}, e o botão pede.</summary>
        GlassMissing,

        /// <summary>HTML: botao_levar.</summary>
        Take,

        /// <summary>Pede o vidro que falta por {0} xelins.</summary>
        Order,

        /// <summary>A mesma combinação já está na estante ou na mesa.</summary>
        Duplicate,

        /// <summary>Nenhum desenho entregue ainda.</summary>
        Empty,

        /// <summary>A legenda depois de levar; {0} é o preço.</summary>
        OnTheTable,

        /// <summary>A mesa está ocupada.</summary>
        OnTheRackWaiting,

        /// <summary>O vidro que faltava foi pedido.</summary>
        OnTheRackOrdered,
    }
}
