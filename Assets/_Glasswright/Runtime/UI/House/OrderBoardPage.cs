using System.Collections.Generic;
using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.UI.House
{
    /// <summary>C01 · o que o quadro de encomendas mostra, com os nomes já na língua do jogo.</summary>
    public sealed class OrderBoardPage
    {
        public OrderBoardPage(OrderBoardSheet sheet) => Sheet = sheet;

        /// <summary>As regras: qual ficha, o andamento, o vidro que falta.</summary>
        public OrderBoardSheet Sheet { get; }

        public string Client { get; set; } = "";

        /// <summary>O endereço da obra; não aparece nas encomendas por carta.</summary>
        public string Place { get; set; } = "";

        /// <summary>O contorno do vitral, em unidades do desenho.</summary>
        public IReadOnlyList<Vector2> Silhouette { get; set; } = new Vector2[0];

        public Vector2 WindowSize { get; set; } = Vector2.one;

        /// <summary>O cliente e o título de cada entregue, na ordem de <see cref="OrderBoardSheet.Past"/>.</summary>
        public List<(string Client, string Title)> Past { get; } = new List<(string, string)>();
    }
}
