using System;
using UnityEngine;

namespace Glasswright.Framework.Content
{
    /// <summary>As figuras de um vitral, na ordem de escolha (HTML: FTQ_FIG_VITRAL[id]).</summary>
    [Serializable]
    public sealed class WindowFiguresData
    {
        [SerializeField] private string _windowId;
        [SerializeField] private string[] _figures;

        public WindowFiguresData(string windowId, string[] figures)
        {
            _windowId = windowId;
            _figures = figures;
        }

        public string WindowId => _windowId;

        public string[] Figures => _figures;
    }
}
