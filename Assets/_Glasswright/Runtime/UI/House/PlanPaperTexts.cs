namespace Glasswright.UI.House
{
    /// <summary>Os textos da planta azul, já na língua do jogo (HTML: gwPlantaSVG, gwTx("planta", eid) e gwT).</summary>
    public sealed class PlanPaperTexts
    {
        /// <summary>"Planta da encomenda" (plantaCab).</summary>
        public string Header = "";

        /// <summary>A obra (P.obra).</summary>
        public string Work = "";

        /// <summary>O lugar (P.local).</summary>
        public string Place = "";

        /// <summary>Quem desenhou (P.des).</summary>
        public string Drawer = "";

        /// <summary>A data (P.data).</summary>
        public string Date = "";

        /// <summary>As notas à mão (P.notas).</summary>
        public string[] Notes = new string[0];

        public string Opening = "";
        public string FrameDetail = "";
        public string Lead = "";
        public string Glass = "";
        public string Frame = "";
        public string Putty = "";
        public string WorkLabel = "";
        public string PlaceLabel = "";
        public string DrawerLabel = "";
        public string DateLabel = "";
        public string ScaleLabel = "";
    }
}
