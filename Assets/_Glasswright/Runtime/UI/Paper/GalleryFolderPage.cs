using System.Collections.Generic;

namespace Glasswright.UI.Paper
{
    /// <summary>E09 · tudo o que a pasta da galeria mostra, já em texto; o que é null some.</summary>
    public sealed class GalleryFolderPage
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }

        /// <summary>O bilhete da Ada, só no 1º dia.</summary>
        public string AdasNote { get; set; }

        public List<GalleryFolderDesign> Designs { get; } = new List<GalleryFolderDesign>();
        public string DesignName { get; set; }

        public string CutsHeading { get; set; }
        public List<GalleryFolderCut> Cuts { get; } = new List<GalleryFolderCut>();

        /// <summary>O carimbo dos cortes que não estão na demo.</summary>
        public string CutsStamp { get; set; }

        /// <summary>A linha sob o carimbo enquanto nenhum corte fechado está em foco.</summary>
        public string CutsNote { get; set; }

        public string SizeHeading { get; set; }
        public List<GalleryFolderSizeChip> Sizes { get; } = new List<GalleryFolderSizeChip>();
        public string GiantsHeading { get; set; }

        /// <summary>"69 peças, fixo neste corte", no lugar dos tamanhos.</summary>
        public string FixedSize { get; set; }

        public string Pays { get; set; }
        public List<string> Extras { get; } = new List<string>();
        public string GlassHeading { get; set; }
        public string Glass { get; set; }
        public string GlassState { get; set; }
        public bool GlassEnough { get; set; }

        /// <summary>O botão; null quando a prancha não pode sair.</summary>
        public string MainButton { get; set; }

        public string Message { get; set; }
    }
}
