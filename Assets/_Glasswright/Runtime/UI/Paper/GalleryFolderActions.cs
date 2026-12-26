using System;

namespace Glasswright.UI.Paper
{
    /// <summary>E09 · o que o App faz com os toques na pasta da galeria; os índices são os da <see cref="GalleryFolderPage"/>.</summary>
    public sealed class GalleryFolderActions
    {
        public Action<int> SelectDesign;
        public Action<int> SelectCut;
        public Action<int> SelectSize;

        /// <summary>Leva a prancha à mesa, ou pede o vidro que falta.</summary>
        public Action Main;

        public Action Leave;
    }
}
