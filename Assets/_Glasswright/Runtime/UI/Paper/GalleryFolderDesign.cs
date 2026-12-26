using UnityEngine;

namespace Glasswright.UI.Paper
{
    /// <summary>E09 · o cartão de um desenho da pasta.</summary>
    public sealed class GalleryFolderDesign
    {
        public RenderTexture Picture { get; set; }
        public string Name { get; set; }

        /// <summary>"inédito em Bath" ou quantas combinações já foram.</summary>
        public string Sold { get; set; }

        public bool Selected { get; set; }
    }
}
