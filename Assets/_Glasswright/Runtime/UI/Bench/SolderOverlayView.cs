using System.Collections.Generic;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Bench;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace Glasswright.UI.Bench
{
    /// <summary>
    /// D06 · os textos da solda por cima da mesa: os rótulos que o HTML escreve no canvas (o "Pontos k de n" acima do
    /// tabuleiro, a dica do medidor junto da junta e os chips das notas que sobem dela), que seguem a câmera da mesa, e o selo de latão do fim (HTML:
    /// gwSelo), na tela. Só mostra: os rótulos vêm do <see cref="ISolderOverlay"/> ligado no Inspector, e os textos,
    /// da Localization (tabela UI). O selo aparece quando a solda termina e sai em 2,3 s (1,8 s com o movimento
    /// reduzido), sem a entrada animada, que fica para o Juice (A03, Fase 4).
    /// Depois da camada da solda (110) em cada quadro, para ler os rótulos do mesmo quadro.
    /// </summary>
    [DefaultExecutionOrder(120)]
    public sealed class SolderOverlayView : MonoBehaviour
    {
        private const string SealVisibleClass = "gw-selo--visivel";
        private const string ChipClasses = "gw-solda__rotulo gw-solda__rotulo--chip";

        // HTML: gwSelo, o .sai aos 2,3 s (1,8 s no movimento reduzido).
        private const float SealTime = 2.3f;
        private const float SealTimeReduced = 1.8f;

        // HTML: .t06 .gw-selo, top: 128px, left: 50%.
        private static readonly double2 SealAnchor = new double2(TableLayout.ScreenWidth / 2, 128);

        [SerializeField] private UIDocument _document;

        [Tooltip("A camada da solda da mesa (implementa ISolderOverlay).")]
        [SerializeField] private MonoBehaviour _source;

        [Header("Rótulos (HTML: desenhar e _gwMedidor)")]
        [Tooltip("{0} chaves fechadas de {1} (HTML: Pontos k de n).")]
        [SerializeField] private LocalizedString _points;
        [SerializeField] private LocalizedString _hold;
        [SerializeField] private LocalizedString _holding;
        [SerializeField] private LocalizedString _releaseNow;
        [SerializeField] private LocalizedString _passed;

        [Header("Chips (HTML: _gwChip)")]
        [SerializeField] private LocalizedString _chipJoints;
        [SerializeField] private LocalizedString _chipHold;
        [SerializeField] private LocalizedString _chipLittle;
        [SerializeField] private LocalizedString _chipRunny;
        [SerializeField] private LocalizedString _chipClean;
        [SerializeField] private LocalizedString _chipGood;

        [Header("Selo do fim (HTML: gwSelo)")]
        [Tooltip("{0} chaves, todas limpas.")]
        [SerializeField] private LocalizedString _sealMaster;
        [Tooltip("{0} gotas limpas de {1}.")]
        [SerializeField] private LocalizedString _sealClean;
        [Tooltip("{0} chaves.")]
        [SerializeField] private LocalizedString _sealFirm;

        private ISolderOverlay _overlay;
        private Label _pointsLabel;
        private Label _meterLabel;
        private VisualElement _chipLayer;

        // Os chips na tela, reaproveitados de quadro em quadro, e o texto de cada um (null para refazer).
        private readonly List<Label> _chips = new List<Label>();
        private readonly List<SolderChipText?> _chipShown = new List<SolderChipText?>();
        private VisualElement _seal;
        private Label _sealText;
        private Locale _locale;
        private TableSolder _sealed;
        private float _sealUntil;

        // O texto mostrado em cada rótulo, para só refazer quando muda.
        private (int count, int total) _pointsShown = (-1, -1);
        private SolderMeterText? _meterShown;

        /// <summary>O texto da contagem na tela; null escondida (para os testes).</summary>
        internal string PointsText => Shown(_pointsLabel) ? _pointsLabel.text : null;

        /// <summary>O texto da dica do medidor na tela; null escondida.</summary>
        internal string MeterText => Shown(_meterLabel) ? _meterLabel.text : null;

        /// <summary>Os textos dos chips na tela, na ordem em que nasceram.</summary>
        internal IEnumerable<string> ChipTexts
        {
            get
            {
                foreach (var c in _chips)
                    if (Shown(c))
                        yield return c.text;
            }
        }

        /// <summary>O texto do selo na tela; null escondido.</summary>
        internal string SealText => _seal != null && _seal.ClassListContains(SealVisibleClass) ? _sealText.text : null;

        private void OnEnable()
        {
            _overlay = _source as ISolderOverlay;
            var root = _document != null ? _document.rootVisualElement : null;
            _pointsLabel = root?.Q<Label>("solder-points");
            _meterLabel = root?.Q<Label>("solder-meter");
            _chipLayer = root?.Q("solder-chips");
            _seal = root?.Q("solder-seal");
            _sealText = root?.Q<Label>("solder-seal-text");
        }

        private void LateUpdate()
        {
            if (_pointsLabel == null || _pointsLabel.panel == null) return;
            if (_locale != LocalizationSettings.SelectedLocale)
            {
                _locale = LocalizationSettings.SelectedLocale;
                _pointsShown = (-1, -1);
                _meterShown = null;
                for (var i = 0; i < _chipShown.Count; i++) _chipShown[i] = null;
            }

            bool points = false, meter = false;
            var chips = 0;
            var labels = _overlay?.Labels;
            // Por índice: o foreach na interface alocaria o enumerador a cada quadro.
            for (var i = 0; labels != null && i < labels.Count; i++)
            {
                var l = labels[i];
                if (l.Kind == SolderLabelKind.Points)
                {
                    points = true;
                    if (_pointsShown != (l.Count, l.Total))
                    {
                        _pointsShown = (l.Count, l.Total);
                        _pointsLabel.text = _points.GetLocalizedString(l.Count, l.Total);
                    }
                    Place(_pointsLabel, l);
                }
                else if (l.Kind == SolderLabelKind.Chip) PlaceChip(chips++, l);
                else
                {
                    meter = true;
                    if (_meterShown != l.MeterText)
                    {
                        _meterShown = l.MeterText;
                        _meterLabel.text = MeterString(l.MeterText).GetLocalizedString();
                    }
                    Place(_meterLabel, l);
                }
            }
            _pointsLabel.style.display = points ? DisplayStyle.Flex : DisplayStyle.None;
            _meterLabel.style.display = meter ? DisplayStyle.Flex : DisplayStyle.None;
            for (var i = chips; i < _chips.Count; i++) _chips[i].style.display = DisplayStyle.None;
            UpdateSeal();
        }

        private LocalizedString MeterString(SolderMeterText text) => text switch
        {
            SolderMeterText.Hold => _hold,
            SolderMeterText.ReleaseNow => _releaseNow,
            SolderMeterText.Passed => _passed,
            _ => _holding,
        };

        private LocalizedString ChipString(SolderChipText text) => text switch
        {
            SolderChipText.Joints => _chipJoints,
            SolderChipText.Hold => _chipHold,
            SolderChipText.Little => _chipLittle,
            SolderChipText.Runny => _chipRunny,
            SolderChipText.Clean => _chipClean,
            _ => _chipGood,
        };

        // O chip i do quadro: a pílula do pool (criada na primeira vez), o texto quando muda, e o centro preso ao
        // tabuleiro pela largura do texto (a do quadro anterior; no primeiro, o chip ainda é transparente).
        private void PlaceChip(int i, SolderLabel l)
        {
            if (_chipLayer == null) return;
            if (i == _chips.Count)
            {
                var chip = new Label { pickingMode = PickingMode.Ignore };
                foreach (var c in ChipClasses.Split(' ')) chip.AddToClassList(c);
                _chipLayer.Add(chip);
                _chips.Add(chip);
                _chipShown.Add(null);
            }
            var e = _chips[i];
            if (_chipShown[i] != l.ChipText)
            {
                _chipShown[i] = l.ChipText;
                e.text = ChipString(l.ChipText).GetLocalizedString();
            }
            var width = e.resolvedStyle.width;
            var x = float.IsNaN(width) || width <= 0 ? l.Position.x : l.CenterX(width);
            e.style.display = DisplayStyle.Flex;
            Place(e, l, new double2(x, l.Position.y));
        }

        private void Place(Label e, SolderLabel l) => Place(e, l, l.Position);

        // A pílula no lugar e no tamanho da mesa: os valores em px da mesa, e a escala do zoom (a distância de 100 px
        // da mesa no painel).
        private void Place(Label e, SolderLabel l, double2 position)
        {
            var at = ToPanel(_overlay.TableToScreenPixel(position));
            var probe = ToPanel(_overlay.TableToScreenPixel(position + new double2(100, 0)));
            var k = Vector2.Distance(at, probe) / 100;
            var s = e.style;
            s.left = at.x;
            s.top = at.y;
            s.scale = new Scale(new Vector3(k, k, 1));
            s.height = (float)l.Height;
            s.fontSize = (float)l.FontSize;
            s.paddingLeft = (float)l.Padding;
            s.paddingRight = (float)l.Padding;
            var radius = (float)l.Radius;
            s.borderTopLeftRadius = radius;
            s.borderTopRightRadius = radius;
            s.borderBottomLeftRadius = radius;
            s.borderBottomRightRadius = radius;
            var width = (float)l.BorderWidth;
            s.borderLeftWidth = width;
            s.borderRightWidth = width;
            s.borderTopWidth = width;
            s.borderBottomWidth = width;
            var border = ToColor(l.Border);
            s.borderLeftColor = border;
            s.borderRightColor = border;
            s.borderTopColor = border;
            s.borderBottomColor = border;
            // O gradiente do chip limpo vira a cor do meio (sem gradiente no USS).
            s.backgroundColor = Color.Lerp(ToColor(l.Fill), ToColor(l.FillBottom), .5f);
            s.opacity = (float)l.Alpha;
            s.color = ToColor(l.Ink);
        }

        private void UpdateSeal()
        {
            if (_seal == null) return;
            var solder = _overlay?.Solder;
            if (solder != null && solder != _sealed && solder.Seal != SolderSeal.None)
            {
                // HTML: gwSelo no _terminar, uma vez por solda.
                _sealed = solder;
                var n = solder.Plan.Keys.Count;
                _sealText.text = solder.Seal switch
                {
                    SolderSeal.Master => _sealMaster.GetLocalizedString(n),
                    SolderSeal.Clean => _sealClean.GetLocalizedString(solder.SealCleanDrops, n),
                    _ => _sealFirm.GetLocalizedString(n),
                };
                _sealUntil = Time.unscaledTime + (_overlay.ReducedMotion ? SealTimeReduced : SealTime);
                _seal.AddToClassList(SealVisibleClass);
            }
            var visible = _seal.ClassListContains(SealVisibleClass);
            if (visible && Time.unscaledTime >= _sealUntil)
            {
                _seal.RemoveFromClassList(SealVisibleClass);
                return;
            }
            if (!visible || _overlay == null) return;
            var at = ToPanel(_overlay.LogicalToScreenPixel(SealAnchor));
            var probe = ToPanel(_overlay.LogicalToScreenPixel(SealAnchor + new double2(100, 0)));
            var k = Vector2.Distance(at, probe) / 100;
            _seal.style.left = at.x;
            _seal.style.top = at.y;
            _seal.style.scale = new Scale(new Vector3(k, k, 1));
        }

        // A janela tem y para cima; o painel, para baixo.
        private Vector2 ToPanel(Vector2 pixel) =>
            RuntimePanelUtils.ScreenToPanel(_pointsLabel.panel, new Vector2(pixel.x, Screen.height - pixel.y));

        private static bool Shown(VisualElement e) => e != null && e.style.display == DisplayStyle.Flex;

        // Bytes sRGB, como o canvas; o UI Toolkit converte.
        private static Color ToColor(ArtColor c) =>
            new Color((float)(c.R / 255), (float)(c.G / 255), (float)(c.B / 255), (float)c.A);
    }
}
