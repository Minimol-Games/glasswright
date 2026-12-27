namespace Glasswright.Core.Characters
{
    /// <summary>
    /// F03 · o texto rico de uma fala com só as primeiras letras à vista. O resto fica transparente, para o balão ter o
    /// tamanho final desde o começo (HTML: F.balao guarda o texto inteiro invisível; GWJUICE.digita conta só o texto).
    /// </summary>
    public static class SpeechReveal
    {
        private const string Hidden = "<alpha=#00>";

        /// <summary>Quantas letras a digitação percorre: as marcas não contam.</summary>
        public static int Length(string rich)
        {
            var count = 0;
            for (var i = 0; i < rich.Length; i++)
            {
                var end = TagEnd(rich, i);
                if (end > i) i = end;
                else count++;
            }
            return count;
        }

        /// <summary>O texto com as primeiras <paramref name="visible"/> letras à vista.</summary>
        public static string Show(string rich, int visible)
        {
            var count = 0;
            for (var i = 0; i < rich.Length; i++)
            {
                var end = TagEnd(rich, i);
                if (end > i) i = end;
                else if (count++ == visible) return rich.Substring(0, i) + Hidden + rich.Substring(i);
            }
            return rich;
        }

        // O fim da marca que começa em i, ou −1. "<" solto é texto.
        private static int TagEnd(string s, int i)
        {
            if (s[i] != '<' || i + 1 >= s.Length || !(char.IsLetter(s[i + 1]) || s[i + 1] == '/')) return -1;
            return s.IndexOf('>', i);
        }
    }
}
