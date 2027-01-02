using System;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Options;
using Glasswright.Core.State;
using Glasswright.Framework.Input;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Glasswright.App
{
    /// <summary>
    /// E11, H · as Opções e a troca dos atalhos de teclado, com os textos delas. Quem abre (a pausa da casa e da bancada, o
    /// menu) diz de qual partida são e o que fazer quando a tela fecha. HTML: data-p="opc" → a tela T10.
    /// </summary>
    public sealed class OptionsController : MonoBehaviour
    {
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

        [Header("Atalhos de teclado (H)")]
        [Tooltip("As Input Actions da bancada, que recebem as teclas trocadas.")]
        [SerializeField] private InputActionAsset _shortcutActions;

        [Tooltip("O nome de cada ação, na ordem do Shortcuts.All.")]
        [SerializeField] private LocalizedString[] _shortcutNames = new LocalizedString[0];

        [Tooltip("As ações que não se trocam (HTML: fixas) e, na mesma ordem, o gesto de cada uma.")]
        [SerializeField] private LocalizedString[] _fixedShortcutNames = new LocalizedString[0];

        [SerializeField] private LocalizedString[] _fixedShortcutKeys = new LocalizedString[0];

        private OptionsMenu _options;
        private GameState _state;
        private IGameContent _content;
        private Action<OptionsOutcome> _left;
        private string _openedLanguage;

        /// <summary>A tela (para os testes).</summary>
        internal OptionsView View => _optionsView;

        internal bool IsOpen => _options != null;

        private static string Language => LocalizationSettings.SelectedLocale?.Identifier.Code;

        /// <summary>
        /// Abre as Opções da partida <paramref name="state"/>; <paramref name="left"/> corre quando a tela fecha.
        /// </summary>
        internal void Open(GameState state, IGameContent content, bool pad, Action<OptionsOutcome> left)
        {
            if (IsOpen) return;
            _state = state;
            _content = content;
            _left = left;
            // A tela e a língua de agora mandam no que o save diz (HTML: fullscreenchange, liga).
            _openedLanguage = Language;
            state.Options[OptionsCatalog.Language] = _openedLanguage;
            state.Options[OptionsCatalog.FullScreen] = FullScreenValue(Screen.fullScreen);
            _options = new OptionsMenu(state, content);
            _optionsView.Show(OptionsContent(), pad, new OptionsActions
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
                Leave = Leave,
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

        // HTML: a tela fecha; o que muda por baixo fica com quem abriu.
        private void Leave()
        {
            if (_options == null) return;
            var outcome = new OptionsOutcome(_options.Changed, Language != _openedLanguage);
            StopListening();
            _options = null;
            _optionsView.Close();
            var left = _left;
            _left = null;
            left?.Invoke(outcome);
        }

        /// <summary>F11 liga e desliga a tela cheia, com ou sem as Opções abertas (HTML: F11 do navegador).</summary>
        internal void WatchFullScreenKey(GameState state)
        {
            if (!(Keyboard.current?.f11Key.wasPressedThisFrame ?? false)) return;
            var full = !Screen.fullScreen;
            Screen.fullScreen = full;
            state.Options[OptionsCatalog.FullScreen] = FullScreenValue(full);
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
                HelpName = LocalizedTexts.At(_optionNames, at),
                Help = LocalizedTexts.At(_optionHelps, at),
                Missing = OptionsCatalog.NeedsPurchase(selected.Id, _options.ValueOf(selected), _state.OwnedTools)
                    ? Options(OptionsText.Missing) : null,
                Defaults = LocalizedTexts.At(_optionDefaults, at),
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
                    Name = LocalizedTexts.At(_optionNames, at),
                    Description = LocalizedTexts.At(_optionDescriptions, at),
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
                    row.Values[v] = LocalizedTexts.At(_optionValues, first + v);
                    if (o.Values[v] == _options.ValueOf(o)) row.Value = v;
                    if (OptionsCatalog.NeedsPurchase(o.Id, o.Values[v], _state.OwnedTools)) row.Dimmed = v;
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

        private string Options(OptionsText text) => LocalizedTexts.At(_optionsTexts, (int)text);

        private int _listening = -1;
        private string _shortcutMessage;

        /// <summary>O nome de uma tecla na língua de agora.</summary>
        internal string KeyName(string key) => KeyNames.Of(key, Options(OptionsText.KeySpace));

        /// <summary>Põe as teclas desta partida nas Input Actions.</summary>
        internal void ApplyShortcuts(GameState state)
        {
            if (_shortcutActions != null) ShortcutBindings.Apply(_shortcutActions, state);
        }

        // HTML: K.click e o botão do pé.
        private void PressShortcut(int shortcut)
        {
            var again = _listening == shortcut;
            StopListening();
            _options.FocusShortcut(shortcut);
            if (shortcut == OptionsMenu.RestoreShortcuts)
            {
                _options.ResetShortcuts();
                ApplyShortcuts(_state);
                _shortcutMessage = Options(OptionsText.KeysRestored);
            }
            else if (!again) _listening = shortcut;
            _optionsView.Refresh(OptionsContent());
        }

        // HTML: R.capturaTecla. O Esc desiste, menos na pausa; a tecla reservada avisa e continua esperando.
        private void OnShortcutKey(string key)
        {
            var action = Shortcuts.All[_listening].Id;
            if (key == null || key == Shortcuts.EscapeKey && action != Shortcuts.Pause) StopListening();
            else if (Shortcuts.IsReserved(key)) _shortcutMessage = LocalizedTexts.At(_optionsTexts, (int)OptionsText.KeyReserved, KeyName(key));
            else
            {
                var name = LocalizedTexts.At(_shortcutNames, _listening);
                _options.FocusShortcut(_listening);
                StopListening();
                var swapped = _options.SetShortcut(key);
                ApplyShortcuts(_state);
                _shortcutMessage = swapped == null
                    ? LocalizedTexts.At(_optionsTexts, (int)OptionsText.KeySet, name, KeyName(key))
                    : LocalizedTexts.At(_optionsTexts, (int)OptionsText.KeysSwapped, name, LocalizedTexts.At(_shortcutNames, ShortcutIndex(swapped)));
            }
            _optionsView.Refresh(OptionsContent());
        }

        private void StopListening()
        {
            _listening = -1;
            _shortcutMessage = null;
        }

        private static int ShortcutIndex(string id)
        {
            for (var i = 0; i < Shortcuts.All.Count; i++)
                if (Shortcuts.All[i].Id == id) return i;
            return -1;
        }

        private ShortcutList ShortcutsContent()
        {
            for (var row = 0; row < _options.Rows.Count; row++)
                if (_options.Rows[row].Id == OptionsCatalog.KeyboardShortcuts)
                    return new ShortcutList
                    {
                        Row = row,
                        Cells = Shortcuts.All.Select((a, i) => new ShortcutCell
                        {
                            Name = LocalizedTexts.At(_shortcutNames, i),
                            Key = i == _listening ? Options(OptionsText.KeyListening) : KeyName(Shortcuts.Keys(_state, a.Id)[0]),
                        }).ToArray(),
                        Fixed = _fixedShortcutNames.Select((n, i) => new ShortcutCell
                        {
                            Name = LocalizedTexts.Of(n), Key = LocalizedTexts.At(_fixedShortcutKeys, i),
                        }).ToArray(),
                        // A opção não tem valores: o texto do único dela é o botão.
                        Restore = LocalizedTexts.At(_optionValues, FirstValueIndex(CatalogIndex(_options.Rows[row]))),
                        Focused = _options.Shortcut,
                        Listening = _listening,
                    };
            return null;
        }

        // HTML: z("atalho:…"), a ajuda de uma tecla: o nome, a ajuda da opção e a tecla padrão.
        private void DescribeShortcut(OptionsPage page, int option)
        {
            page.Missing = _shortcutMessage;
            page.Defaults = null;
            if (_options.Shortcut < 0 || _options.Shortcut == OptionsMenu.RestoreShortcuts) return;
            page.HelpName = LocalizedTexts.At(_shortcutNames, _options.Shortcut);
            var or = " " + Options(OptionsText.KeyOr) + " ";
            page.Defaults = LocalizedTexts.At(_optionDefaults, option,
                string.Join(or, Shortcuts.All[_options.Shortcut].DefaultKeys.Select(KeyName)));
        }
    }
}
