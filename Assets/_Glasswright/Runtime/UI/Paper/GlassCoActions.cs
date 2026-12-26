using System;
using Glasswright.Core.Counter;

namespace Glasswright.UI.Paper
{
    /// <summary>O que cada toque do balcão pede ao App (E02; HTML: SCR.loja key e act).</summary>
    public sealed class GlassCoActions
    {
        public Action<CounterKey> Press;

        /// <summary>A folha na posição da prateleira.</summary>
        public Action<int> Sheet;

        public Action<int> Drawer;

        /// <summary>A quantidade da bandeja, em décimos de m².</summary>
        public Action<int> Tenths;

        public Action Add;

        public Action<int> CrossOut;

        public Action Talk;

        public Action Leave;

        /// <summary>A resposta da saída: pagar, ou sair sem pagar.</summary>
        public Action<bool> Answer;

        /// <summary>"Mostrar a pasta": a galeria de Bath, na oficina.</summary>
        public Action Gallery;
    }
}
