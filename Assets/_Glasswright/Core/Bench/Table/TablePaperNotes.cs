using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · os papeizinhos soltos na mesa (HTML: ftx_papelzinho): cada um aparece num ponto da tela, com x entre 220 e
    /// 1700, fica o tempo dado e some; vários podem estar à vista juntos.
    /// </summary>
    public sealed class TablePaperNotes
    {
        /// <summary>Os limites de x do papel (HTML: max(220, min(1700, x))).</summary>
        public const double MinX = 220, MaxX = 1700;

        private readonly List<TablePaperNote> _shown = new List<TablePaperNote>();

        /// <summary>Os papéis à vista, do mais antigo ao mais novo.</summary>
        public IReadOnlyList<TablePaperNote> Shown => _shown;

        /// <summary>Põe um papel com <paramref name="text"/> em <paramref name="at"/> por <paramref name="seconds"/> s.</summary>
        public void Push(string text, double2 at, double seconds)
        {
            if (string.IsNullOrEmpty(text)) return;
            _shown.Add(new TablePaperNote(text, new double2(math.clamp(at.x, MinX, MaxX), at.y), seconds));
        }

        /// <summary>Passa <paramref name="dt"/> s e tira os papéis vencidos.</summary>
        public void Advance(double dt)
        {
            for (var i = _shown.Count - 1; i >= 0; i--)
            {
                var n = _shown[i];
                n.Age += dt;
                if (n.Age >= n.Seconds) _shown.RemoveAt(i);
            }
        }

        public void Clear() => _shown.Clear();
    }
}
