using System;
using System.Linq;
using Glasswright.Core.Options;
using Glasswright.Framework.Input;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // H · os atalhos de teclado da bancada: a lista nas Opções, a troca e as Input Actions (HTML: controles.atalhos).
    public sealed partial class HouseBootstrap
    {
        [Header("Atalhos de teclado (H)")]
        [Tooltip("A tecla da pausa na bancada, além do Esc (HTML: pausa).")]
        [SerializeField] private InputActionReference _benchPauseKey;

        [Tooltip("O nome de cada ação, na ordem do Shortcuts.All.")]
        [SerializeField] private LocalizedString[] _shortcutNames = new LocalizedString[0];

        [Tooltip("As ações que não se trocam (HTML: fixas) e, na mesma ordem, o gesto de cada uma.")]
        [SerializeField] private LocalizedString[] _fixedShortcutNames = new LocalizedString[0];

        [SerializeField] private LocalizedString[] _fixedShortcutKeys = new LocalizedString[0];

        private int _listening = -1;
        private string _shortcutMessage;

        private string KeyName(string key) => KeyNames.Of(key, Options(OptionsText.KeySpace));

        internal void ApplyShortcuts()
        {
            if (_benchPauseKey != null) ShortcutBindings.Apply(_benchPauseKey.action.actionMap.asset, State);
        }

        // Os textos da mesa e da lição da prateleira com as teclas de agora.
        private void ShowShortcuts(params GameObject[] roots)
        {
            var labels = new ShortcutLabels(State, KeyName);
            foreach (var root in roots)
            foreach (var view in root.GetComponentsInChildren<IKeyLabels>(true))
                view.SetKeyLabels(labels);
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
                ApplyShortcuts();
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
            else if (Shortcuts.IsReserved(key)) _shortcutMessage = At(_optionsTexts, (int)OptionsText.KeyReserved, KeyName(key));
            else
            {
                var name = At(_shortcutNames, _listening);
                _options.FocusShortcut(_listening);
                StopListening();
                var swapped = _options.SetShortcut(key);
                ApplyShortcuts();
                _shortcutMessage = swapped == null
                    ? At(_optionsTexts, (int)OptionsText.KeySet, name, KeyName(key))
                    : At(_optionsTexts, (int)OptionsText.KeysSwapped, name, At(_shortcutNames, ShortcutIndex(swapped)));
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
                            Name = At(_shortcutNames, i),
                            Key = i == _listening ? Options(OptionsText.KeyListening) : KeyName(Shortcuts.Keys(State, a.Id)[0]),
                        }).ToArray(),
                        Fixed = _fixedShortcutNames.Select((n, i) => new ShortcutCell
                        {
                            Name = Text(n), Key = At(_fixedShortcutKeys, i),
                        }).ToArray(),
                        // A opção não tem valores: o texto do único dela é o botão.
                        Restore = At(_optionValues, FirstValueIndex(CatalogIndex(_options.Rows[row]))),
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
            page.HelpName = At(_shortcutNames, _options.Shortcut);
            var or = " " + Options(OptionsText.KeyOr) + " ";
            page.Defaults = At(_optionDefaults, option,
                string.Join(or, Shortcuts.All[_options.Shortcut].DefaultKeys.Select(KeyName)));
        }
    }
}
