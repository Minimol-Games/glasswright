using Glasswright.Core.House;
using Glasswright.Core.State;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// A estante de vidro da oficina (C02): liga as folhas conforme o estoque de cada família (HTML: T14 #10). As 40
    /// folhas ficam no prefab da estação, nas posições do HTML, na ordem prateleira × coluna.
    /// </summary>
    public sealed class GlassRackView : MonoBehaviour
    {
        [Tooltip("As 40 folhas: prateleira de baixo (colunas 0–19), depois a de cima.")]
        [SerializeField] private GameObject[] _sheets = new GameObject[GlassRack.Sheets];

        public int Count => _sheets.Length;

        public bool IsShown(int row, int column) => Sheet(row, column) is { } s && s.activeSelf;

        public int ShownCount()
        {
            var n = 0;
            foreach (var s in _sheets)
                if (s != null && s.activeSelf) n++;
            return n;
        }

        public void Sync(GlassState glass)
        {
            for (var row = 0; row < GlassRack.Rows; row++)
            for (var column = 0; column < GlassRack.Columns; column++)
            {
                var sheet = Sheet(row, column);
                if (sheet != null) sheet.SetActive(GlassRack.IsShown(glass, row, column));
            }
        }

        private GameObject Sheet(int row, int column)
        {
            var i = row * GlassRack.Columns + column;
            return i < _sheets.Length ? _sheets[i] : null;
        }
    }
}
