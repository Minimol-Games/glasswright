using Glasswright.Core.House;
using Glasswright.Core.State;
using Glasswright.Core.Windows;
using Glasswright.Framework.Picking;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    /// <summary>
    /// C15 · o caixote do pátio. Por ora sem a tela 3D da expedição: o clique no caixote com os painéis no cavalete faz a
    /// casa embalar tudo de uma vez (v10 C2) e mostra a linha da etapa com a fala do Sr. Tobin; o clique seguinte carrega
    /// o caixote na carroça. HTML: ln("expedicao") "Embalar tudo de uma vez", NV.etapaDiz("cx"), NV.tobinLine e hLoad.
    /// </summary>
    public sealed partial class HouseBootstrap
    {
        [Header("Caixote (C15)")]
        [Tooltip("A linha da etapa feita pela casa (GWt 97669716, NV.ETAPA.cx).")]
        [SerializeField] private LocalizedString _cratePacked;

        [Tooltip("A fala do Sr. Tobin na encomenda presencial: {0} painéis, {1} lugar, {2} frase (GWt e7f17744).")]
        [SerializeField] private LocalizedString _crateTobinCity;

        [Tooltip("\"Eles vão em pé…\" e \"Ele vai em pé…\" (GWt 686a9821 e 7a26aa47).")]
        [SerializeField] private LocalizedString[] _crateTobinUpright = new LocalizedString[2];

        [Tooltip("\"um painel\", \"dois painéis\", \"três painéis\" (HTML: NV.painelExt).")]
        [SerializeField] private LocalizedString[] _panelWords = new LocalizedString[3];

        [Tooltip("As falas do Sr. Tobin, uma por dia (HTML: NV.FALAS.cam).")]
        [SerializeField] private LocalizedString[] _tobinRemarks = new LocalizedString[0];

        [Tooltip("O caixote na carroça da encomenda presencial: {0} lugar (GWt e59be300).")]
        [SerializeField] private LocalizedString _crateLoadedCity;

        private const string CrateYardStation = "caixote";

        // HTML: Pf da estação caixote → Ls("expedicao"); a casa toca "Embalar tudo" e o jogador carrega a carroça.
        private bool TryCrate(Hotspot h)
        {
            if (Navigation.Current != RoomIds.Yard || _house.Current.StationId(h) != CrateYardStation) return false;
            if (State.CurrentOrder == null || (State.Panels != PanelsLocation.Yard && State.Panels != PanelsLocation.Crate))
                return false;
            var crate = new CrateSession(State, _content);
            if (crate.PackAll()) ShowPlain(Text(_cratePacked) + "<br>" + TobinLine());
            else if (crate.Load())
            {
                // A encomenda por carta (Sr. Tobin sai com o caixote, NV.depart) vem com a próxima parte.
                if (!crate.IsLetter) ShowPlain(Format(_crateLoadedCity, PlaceName(State.CurrentOrder)));
            }
            else return false;
            RefreshMarker();
            return true;
        }

        // HTML: NV.tobinLine = NV.tobinBase() + "<br>“" + NV.FALAS.cam[(dia − 1) % n] + "”".
        private string TobinLine()
        {
            var n = WindowPanels.Count(_content.StainedGlassShape(_content.OrderStainedGlass(State.CurrentOrder)).Height);
            var words = n >= 1 && n <= _panelWords.Length ? Text(_panelWords[n - 1]) : PanelCountText(n);
            if (words.Length > 0) words = char.ToUpper(words[0]) + words.Substring(1);
            var line = Format(_crateTobinCity, words, PlaceName(State.CurrentOrder), Text(_crateTobinUpright[n > 1 ? 0 : 1]));
            if (_tobinRemarks.Length == 0) return line;
            return line + "<br>\u201C" + Text(_tobinRemarks[CrateSession.TobinRemark(State.Day, _tobinRemarks.Length)]) + "\u201D";
        }
    }
}
