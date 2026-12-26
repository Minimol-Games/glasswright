using System;
using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>E08 · a figura de uma demonstração, pelo nome dela no cartão (HTML: dm).</summary>
    [Serializable]
    public struct ToolDemoPicture
    {
        public string Demo;
        public Texture2D Picture;
    }
}
