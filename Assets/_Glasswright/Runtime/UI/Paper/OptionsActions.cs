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

        public Action Leave;
    }
}
