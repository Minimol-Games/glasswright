using System;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C03 · o que o pátio mostra da encomenda em curso, da prancha de Bath e do vidro que chegou. HTML: We.sync (os
    /// painéis no cavalete), "Embalar tudo de uma vez" e hLoad (o caixote), NV.galCaixoteVis (o de Bath) e o cg da
    /// charrete (a carga de vidro). Sai do estado, então continua certo depois de carregar o save.
    /// </summary>
    public readonly struct YardScene : IEquatable<YardScene>
    {
        public YardScene(CratePlace crate, bool crateMarked, bool panelsOnEasel, string cargoFamily)
        {
            Crate = crate;
            CrateMarked = crateMarked;
            PanelsOnEasel = panelsOnEasel;
            CargoFamily = cargoFamily;
        }

        public CratePlace Crate { get; }

        /// <summary>O caixote tem os pregos, o FRÁGIL e a etiqueta escrita; o de Bath leva a etiqueta em branco.</summary>
        public bool CrateMarked { get; }

        public bool PanelsOnEasel { get; }

        /// <summary>A família com mais vidro na carga, ou null sem carga (HTML: lm.color por NV.FAMCOR).</summary>
        public string CargoFamily { get; }

        /// <summary>A charrete está no pátio.</summary>
        public bool CartHere => Crate != CratePlace.Gone;

        /// <param name="s">O estado do jogo.</param>
        /// <param name="bathCrateLoaded">O Sr. Tobin já pôs o caixote de Bath na charrete e ainda fala.</param>
        /// <param name="cartLeft">A charrete saiu com um caixote hoje; ela volta no dia seguinte (HTML: NV.resetCart).</param>
        public static YardScene Of(GameState s, bool bathCrateLoaded = false, bool cartLeft = false)
        {
            if (cartLeft) return new YardScene(CratePlace.Gone, false, false, null);
            var order = s.Panels == PanelsLocation.Crate || s.Panels == PanelsLocation.Cart;
            var crate = CratePlace.Open;
            if (s.Panels == PanelsLocation.Cart) crate = CratePlace.OnCart;
            else if (s.Panels == PanelsLocation.Crate) crate = CratePlace.Closed;
            // HTML: galCaixoteVis não mexe no caixote enquanto os painéis de um cliente estão no pátio.
            else if (s.Panels != PanelsLocation.Yard && s.ActiveBoard?.Stage == BoardStage.Crate)
                crate = bathCrateLoaded ? CratePlace.OnCart : CratePlace.Closed;
            return new YardScene(crate, order, s.Panels == PanelsLocation.Yard, MostOf(s.Glass));
        }

        private static string MostOf(GlassState glass)
        {
            var cargo = glass?.Cargo;
            if (cargo == null) return null;
            string most = null;
            var best = -1.0;
            foreach (var family in cargo.Families)
            {
                var amount = cargo.Get(family);
                if (amount <= best) continue;
                best = amount;
                most = family;
            }
            return most;
        }

        public bool Equals(YardScene other) => Crate == other.Crate && CrateMarked == other.CrateMarked
            && PanelsOnEasel == other.PanelsOnEasel && CargoFamily == other.CargoFamily;

        public override bool Equals(object obj) => obj is YardScene other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Crate, CrateMarked, PanelsOnEasel, CargoFamily);
    }
}
