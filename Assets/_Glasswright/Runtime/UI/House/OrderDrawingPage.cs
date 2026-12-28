using System.Collections.Generic;
using Glasswright.Core.House;
using Glasswright.Core.State;
using UnityEngine;

namespace Glasswright.UI.House
{
    /// <summary>C01 · o que o desenho da encomenda mostra, já na língua do jogo. HTML: O0.</summary>
    public sealed class OrderDrawingPage
    {
        /// <summary>O lugar do vitral, das cotas e da figura.</summary>
        public OrderDrawingSketch Sketch { get; set; }

        /// <summary>Falta medir o vão na casa do cliente (HTML: NV.semMedida).</summary>
        public bool NotMeasured { get; set; }

        /// <summary>A medida veio na carta do cliente: as cotas não têm precisão.</summary>
        public bool ByLetter { get; set; }

        /// <summary>O grau de cada cota medida, pela chave do estado (HTML: de.medG).</summary>
        public IReadOnlyDictionary<string, MeasureGrade> Grades { get; set; }

        /// <summary>O vitral, já desbotado.</summary>
        public Texture Art { get; set; }

        public string Title { get; set; } = "";

        /// <summary>HTML: NV.dimTxt.</summary>
        public string Size { get; set; } = "";

        public string Client { get; set; } = "";

        /// <summary>O dia da medida, curto.</summary>
        public string MeasuredOn { get; set; } = "";
    }
}
