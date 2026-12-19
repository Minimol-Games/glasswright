using System;
using Glasswright.Core.Calendar;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// O que dizem as legendas de perto das estações que leem o estado (C01–C03). A apresentação escolhe os textos
    /// localizados a partir disto.
    /// </summary>
    public static class ZoomCaptions
    {
        /// <summary>
        /// A placa da porta (HTML: ge.st placa, caption): o texto muda com uma encomenda em produção (de.cur) e ganha a
        /// linha do Sr. Tobin com vidro pedido (de.vid.pedido).
        /// </summary>
        public static SignCaption Sign(GameState s) =>
            new SignCaption(s.CurrentOrder != null, s.Glass?.Ordered != null);

        /// <summary>
        /// O calendário (HTML: ge.st cal, caption): a data longa do dia (NV.dataTxt(NV.dia()).longo) e, com encomenda em
        /// produção, o título dela.
        /// </summary>
        public static CalendarCaption Calendar(GameState s) =>
            new CalendarCaption(CalendarRules.DateOfDay(Math.Max(1, s.Day)), s.CurrentOrder);
    
        /// <summary>
        /// A estante de vidro (C02; HTML: ge.st vidros, caption): "Chegou vidro" depois da descarga (de.vid.novo), a
        /// legenda que conta o vidro só no modo "on" (NV.vidMode), o que vem a caminho (carga, senão pedido) e se já há
        /// desenho montado (NV.vidMontados) para a pasta da galeria.
        /// </summary>
        public static GlassRackCaption GlassRack(GameState s)
        {
            var g = s.Glass;
            return new GlassRackCaption(g != null && g.JustArrived, s.GlassMode == GlassMode.On,
                g == null ? null : g.Cargo ?? g.Ordered, AnyBuilt(s));
        }

        /// <summary>Olhar a estante apaga o "Chegou vidro" (HTML: act da estante, de.vid.novo = !1).</summary>
        public static void LookAtGlassRack(GameState s)
        {
            if (s.Glass != null) s.Glass.JustArrived = false;
        }

        // HTML: NV.vidMontados().length > 0, sem precisar do conteúdo para mapear encomenda → desenho.
        private static bool AnyBuilt(GameState s)
        {
            if (s.GalleryShownDesigns.Count > 0) return true;
            foreach (var e in s.Orders.Ids)
            {
                var st = s.Orders[e];
                if (st == OrderStage.Delivered || st == OrderStage.Built || (e == s.CurrentOrder && s.Built)) return true;
            }
            return false;
        }
    
        /// <summary>Quantas falas o carinho na égua tem (HTML: NV.eguaCarinho, F).</summary>
        public const int MarePatLines = 4;

        /// <summary>
        /// A charrete do Sr. Tobin (C03; HTML: ge.st carroca, caption): a carga a descarregar, senão o caixote na carroça
        /// (de.panels === "carroca"), senão a frase da carroça com a linha do vidro pedido.
        /// </summary>
        public static CartCaption Cart(GameState s) =>
            new CartCaption(s.Glass?.Cargo, s.Panels == PanelsLocation.Cart, s.Glass?.Ordered != null);

        /// <summary>
        /// A fala do carinho na égua (HTML: NV.eguaCarinho): o 1º carinho é sempre o focinho; depois, roda com o dia,
        /// F[(n + dia) % 4]. <paramref name="pats"/> conta desde 1 e não vai no save (NV._eguaN).
        /// </summary>
        public static int MarePatLine(int pats, int day) => pats == 1 ? 0 : ((pats + day) % MarePatLines + MarePatLines) % MarePatLines;
    }
}
