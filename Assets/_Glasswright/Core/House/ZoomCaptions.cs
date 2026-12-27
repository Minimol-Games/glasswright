using System;
using System.Collections.Generic;
using Glasswright.Core.Calendar;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.Windows;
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
        internal static bool AnyBuilt(GameState s)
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
    
        /// <summary>Quantas etiquetas a legenda do muro lista (HTML: NV.muroTexto, L.slice(-6)).</summary>
        public const int DispatchWallCaptionLabels = 6;

        /// <summary>As etiquetas de papel que cabem no muro (HTML: L.slice(0, 12)).</summary>
        public const int DispatchWallPapers = 12;

        /// <summary>
        /// O muro dos despachos (C03; HTML: NV.muroLista): as encomendas entregues, na ordem de de.o, com o dia do despacho
        /// (de.desp), e depois as vendas a Bath, na ordem de f.s.galJa. Vazio, a estação fica desligada (off).
        /// </summary>
        public static IReadOnlyList<DispatchLabel> DispatchWall(GameState s)
        {
            var labels = new List<DispatchLabel>();
            foreach (var id in s.Orders.Ids)
                if (s.Orders[id] == OrderStage.Delivered)
                    labels.Add(new DispatchLabel(id, null, s.DispatchDay.TryGetValue(id, out var day) ? day : 0));
            foreach (var sale in s.GallerySold)
                labels.Add(new DispatchLabel(null, sale.Key.Split('|')[0], sale.Value));
            return labels;
        }

        /// <summary>As etiquetas da legenda do muro: as 6 últimas, da mais nova à mais velha (HTML: L.slice(-6).reverse()).</summary>
        public static IReadOnlyList<DispatchLabel> DispatchWallCaption(GameState s)
        {
            var all = DispatchWall(s);
            var labels = new List<DispatchLabel>();
            for (var i = all.Count - 1; i >= 0 && labels.Count < DispatchWallCaptionLabels; i--) labels.Add(all[i]);
            return labels;
        }
    
        /// <summary>
        /// O quadro de encomendas (C01; HTML: ge.st quadro, caption): a encomenda aceita presa no quadro; senão a 1ª
        /// carta guardada, com o vidro que falta e onde ele está; senão quantas janelas já foram entregues.
        /// </summary>
        public static BoardCaption Board(GameState s, IGameContent c)
        {
            var g = s.Glass;
            var guarded = g != null && g.Guarded.Count > 0 ? g.Guarded[0] : null;
            var delivered = 0;
            foreach (var id in c.OrderSequence)
                if (s.Orders[id] == OrderStage.Delivered) delivered++;
            return new BoardCaption(s.Accepted ? s.CurrentOrder : null, guarded,
                guarded == null ? new GlassAmounts() : GlassFlow.Shortfall(s, c, guarded),
                g?.Cargo != null, g?.Ordered != null, delivered);
        }
    
        /// <summary>
        /// O desenho da encomenda (C01; HTML: ge.st vidi, caption): a encomenda em produção, se ainda falta medir o vão
        /// (NV.semMedida) e a medida dele (NV.dimTxt).
        /// </summary>
        public static DrawingCaption Drawing(GameState s, IGameContent c)
        {
            var id = s.CurrentOrder;
            if (id == null) return default;
            return new DrawingCaption(id, s.CurrentKind == OrderKind.City && !s.Measured,
                WindowSize.Of(c.StainedGlassShape(c.OrderStainedGlass(id))), s.CurrentKind == OrderKind.Letter);
        }
    
        /// <summary>
        /// A carta guardada que o quadro aceita de perto (HTML: act da estação quadro): sem encomenda em produção, a 1ª
        /// carta guardada, quando o vidro dela já está na estante (NV.vidOk). Null se não há o que aceitar.
        /// </summary>
        public static string BoardAcceptable(GameState s, IGameContent c)
        {
            var g = s.Glass;
            if (s.CurrentOrder != null || g == null || g.Guarded.Count == 0) return null;
            var id = g.Guarded[0];
            return GlassFlow.HasGlassFor(s, c, id) ? id : null;
        }
    }
}
