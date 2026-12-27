using System;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

namespace Glasswright.App.House
{
    // E11 · as Opções, abertas pela pausa da casa e da bancada (HTML: data-p="opc" → a tela T10).
    public sealed partial class HouseBootstrap
    {
        [Header("Opções (E11)")]
        [SerializeField] private OptionsView _optionsView;

        [Tooltip("Os textos da tela, na ordem do OptionsText.")]
        [SerializeField] private LocalizedString[] _optionsTexts = new LocalizedString[0];

        [Tooltip("O nome de cada opção, na ordem do OptionsCatalog.All.")]
        [SerializeField] private LocalizedString[] _optionNames = new LocalizedString[0];

        [Tooltip("A linha embaixo do nome, na mesma ordem.")]
        [SerializeField] private LocalizedString[] _optionDescriptions = new LocalizedString[0];

        [Tooltip("O que a ajuda diz, na mesma ordem.")]
        [SerializeField] private LocalizedString[] _optionHelps = new LocalizedString[0];

        [Tooltip("O fim da ajuda, com o valor em cada jeito de jogar ou o padrão, na mesma ordem.")]
        [SerializeField] private LocalizedString[] _optionDefaults = new LocalizedString[0];

        [Tooltip("O nome de cada valor: todos os da primeira opção, depois os da segunda…")]
        [SerializeField] private LocalizedString[] _optionValues = new LocalizedString[0];

        private OptionsMenu _options;
        private IDisposable _optionsLayer;
        private string _openedLanguage;

        /// <summary>A tela de Opções (para os testes).</summary>
        internal OptionsView OptionsScreen => _optionsView;

        internal void OpenOptions()
        {
            if (_optionsView == null || _optionsLayer != null) return;
            _optionsLayer = Owner.Open(InputLayer.Pause);
            // A tela e a língua de agora mandam no que o save diz (HTML: fullscreenchange, liga).
            _openedLanguage = Language;
            State.Options[OptionsCatalog.Language] = _openedLanguage;
            State.Options[OptionsCatalog.FullScreen] = FullScreenValue(Screen.fullScreen);
            _options = new OptionsMenu(State, _content);
            _optionsView.Show(OptionsContent(), WithGamepad, new OptionsActions
            {
                Tab = tab => AtTheOptions(() => _options.Open((OptionTab)tab)),
                MoveTab = direction => AtTheOptions(() => _options.MoveTab(direction)),
                Move = direction =>
                {
                    _shortcutMessage = null;
                    _options.Move(direction);
                    _optionsView.Refresh(OptionsContent(), true);
                },
                Focus = row =>
                {
                    if (row == _options.Index && _options.Shortcut < 0 || _listening >= 0) return;
                    _shortcutMessage = null;
                    _options.Focus(row);
                    _optionsView.Refresh(OptionsContent());
                },
                Step = direction => AfterChoosing(_options.Step(direction), true),
                Press = () =>
                {
                    if (_options.Shortcut >= 0) PressShortcut(_options.Shortcut);
                    else AfterChoosing(_options.Step(1));
                },
                FocusShortcut = shortcut =>
                {
                    if (shortcut == _options.Shortcut || _listening >= 0) return;
                    _shortcutMessage = null;
                    _options.FocusShortcut(shortcut);
                    _optionsView.Refresh(OptionsContent());
                },
                PressShortcut = PressShortcut,
                Key = OnShortcutKey,
                Choose = (row, value) => AfterChoosing(_options.Choose(row, value)),
                Leave = LeaveOptions,
            });
        }

        private void AtTheOptions(Action act)
        {
            StopListening();
            act();
            _optionsView.Rebuild(OptionsContent());
        }

        // As opções da mesa e do ofício valem quando a etapa delas chega; a tela cheia e a língua, na hora.
        private void AfterChoosing(bool changed, bool scroll = false)
        {
            var id = _options.Selected.Id;
            if (changed && id == OptionsCatalog.FullScreen)
                Screen.fullScreen = _options.ValueOf(_options.Selected) == FullScreenValue(true);
            if (changed && id == OptionsCatalog.Language)
            {
                LocalizationSettings.SelectedLocale =
                    LocalizationSettings.AvailableLocales.GetLocale(_options.ValueOf(_options.Selected));
                _optionsView.Rebuild(OptionsContent());
                return;
            }
            if (_options.Shortcut >= 0) _shortcutMessage = null;
            _optionsView.Refresh(OptionsContent(), scroll && _options.Shortcut >= 0);
        }

        // HTML: volta à casa, sem a pausa (NV.resume), ou à mesa, com as opções novas. A camada sai no quadro seguinte,
        // para a tecla que fechou a tela não chegar à casa.
        private async void LeaveOptions()
        {
            if (_options == null) return;
            var changed = _options.Changed;
            StopListening();
            _options = null;
            _optionsView.Close();
            if (BenchOpen && changed)
            {
                ShowShortcuts(_benchSceneLoaded.GetRootGameObjects());
                KeepTable();
                ShowTable(null);
            }
            _session?.Request();
            if (Language != _openedLanguage && ReloadHouse()) return;
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            _optionsLayer?.Dispose();
            _optionsLayer = null;
        }

        // Cartas, mapa e calendário são desenhados na língua em que a casa abriu: ela recarrega com a mesma partida (HTML:
        // GW102.idioma → location.replace). Aberta direto no Editor, a casa não tem partida para retomar.
        private bool ReloadHouse()
        {
            if (_session == null) return false;
            KeepTable();
            SceneManager.LoadScene(gameObject.scene.name);
            return true;
        }

        // HTML: F11 do navegador.
        private void WatchFullScreenKey()
        {
            if (!(Keyboard.current?.f11Key.wasPressedThisFrame ?? false)) return;
            var full = !Screen.fullScreen;
            Screen.fullScreen = full;
            State.Options[OptionsCatalog.FullScreen] = FullScreenValue(full);
            if (_options != null) _optionsView.Refresh(OptionsContent());
        }

        private static string FullScreenValue(bool on) => on ? "ligada" : "desligada";

        private OptionsPage OptionsContent()
        {
            var tabs = new string[(int)OptionTab.Language + 1];
            for (var i = 0; i < tabs.Length; i++) tabs[i] = Options(OptionsText.TabCraft + i);
            var selected = _options.Selected;
            var at = CatalogIndex(selected);
            var page = new OptionsPage
            {
                Title = Options(OptionsText.Title),
                Tabs = tabs,
                Tab = (int)_options.Tab,
                Rows = OptionRows(),
                Focused = _options.Index,
                HelpHeading = Options(OptionsText.HelpHeading),
                HelpName = At(_optionNames, at),
                Help = At(_optionHelps, at),
                Missing = OptionsCatalog.NeedsPurchase(selected.Id, _options.ValueOf(selected), State.OwnedTools)
                    ? Options(OptionsText.Missing) : null,
                Defaults = At(_optionDefaults, at),
                Keys = Options(OptionsText.Keys),
                PadKeys = Options(OptionsText.PadKeys),
                Shortcuts = ShortcutsContent(),
            };
            if (selected.Id == OptionsCatalog.KeyboardShortcuts) DescribeShortcut(page, at);
            // HTML: a linha de baixo da ajuda, R.gamepadPronto ? gamepadOk : gamepadDepois.
            if (selected.Id == OptionsCatalog.Gamepad)
                page.Missing = Options(GamepadSwitch.Connected ? OptionsText.PadConnected : OptionsText.PadLater);
            return page;
        }

        private OptionsRow[] OptionRows()
        {
            var rows = new OptionsRow[_options.Rows.Count];
            var group = OptionGroup.None;
            for (var i = 0; i < rows.Length; i++)
            {
                var o = _options.Rows[i];
                var at = CatalogIndex(o);
                var row = rows[i] = new OptionsRow
                {
                    Name = At(_optionNames, at),
                    Description = At(_optionDescriptions, at),
                    Values = new string[o.Values.Count],
                };
                if (o.Id == OptionsCatalog.KeyboardShortcuts)
                {
                    row.Values = new string[0];
                    continue;
                }
                var first = FirstValueIndex(at);
                for (var v = 0; v < o.Values.Count; v++)
                {
                    row.Values[v] = At(_optionValues, first + v);
                    if (o.Values[v] == _options.ValueOf(o)) row.Value = v;
                    if (OptionsCatalog.NeedsPurchase(o.Id, o.Values[v], State.OwnedTools)) row.Dimmed = v;
                }
                if (o.Group == group) continue;
                group = o.Group;
                row.Group = Options(OptionsText.GroupCraftSteps + ((int)group - 1));
                if (group == OptionGroup.CraftSteps) row.Intro = Options(OptionsText.CraftIntro);
                if (group == OptionGroup.CraftOthers) row.Before = Options(OptionsText.CraftOutro);
            }
            return rows;
        }

        private static int CatalogIndex(OptionEntry o)
        {
            for (var i = 0; i < OptionsCatalog.All.Count; i++)
                if (OptionsCatalog.All[i] == o) return i;
            return -1;
        }

        private static int FirstValueIndex(int option)
        {
            var n = 0;
            for (var i = 0; i < option; i++) n += OptionsCatalog.All[i].Values.Count;
            return n;
        }

        private string Options(OptionsText text) => At(_optionsTexts, (int)text);
    }
}
