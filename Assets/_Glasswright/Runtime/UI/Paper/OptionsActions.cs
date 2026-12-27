using System;

namespace Glasswright.UI.Paper
{
    /// <summary>E11 · o que o App faz com os toques nas Opções.</summary>
    public sealed class OptionsActions
    {
        /// <summary>Abre a aba de índice dado.</summary>
        public Action<int> Tab;

        /// <summary>A aba seguinte ou anterior.</summary>
        public Action<int> MoveTab;

        /// <summary>A linha seguinte ou anterior.</summary>
        public Action<int> Move;

        /// <summary>O ponteiro entrou na linha.</summary>
        public Action<int> Focus;

        /// <summary>O valor seguinte ou anterior da linha em foco.</summary>
        public Action<int> Step;

        /// <summary>Escolhe um valor de uma linha.</summary>
        public Action<int, int> Choose;

        /// <summary>Enter, Espaço ou A na linha em foco.</summary>
        public Action Press;

        /// <summary>O ponteiro entrou numa tecla da lista, ou no botão de restaurar.</summary>
        public Action<int> FocusShortcut;

        /// <summary>O clique numa tecla da lista, ou no botão de restaurar.</summary>
        public Action<int> PressShortcut;

        /// <summary>A tecla nova, pelo nome do Input System; null desiste (B do gamepad).</summary>
        public Action<string> Key;

        public Action Leave;
    }
}
