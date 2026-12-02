using System;

namespace Glasswright.Persistence
{
    /// <summary>O save não pôde ser lido: não é JSON, não tem versão ou é de uma versão mais nova que o jogo.</summary>
    public sealed class SaveFormatException : Exception
    {
        public SaveFormatException(string message, Exception inner = null) : base(message, inner)
        {
        }
    }
}
