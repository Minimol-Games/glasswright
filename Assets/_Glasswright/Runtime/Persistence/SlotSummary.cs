using System;
using Glasswright.Core.State;

namespace Glasswright.Persistence
{
    /// <summary>A11 · o que a tela dos jogos salvos mostra de um espaço (HTML: cada item de f.espacos()).</summary>
    public sealed class SlotSummary
    {
        internal SlotSummary(int number, bool isLast, GameState state, DateTimeOffset? savedAt, bool unreadable)
        {
            Number = number;
            IsLast = isLast;
            State = state;
            SavedAt = savedAt;
            Unreadable = unreadable;
        }

        /// <summary>1, 2 ou 3.</summary>
        public int Number { get; }

        /// <summary>O último espaço jogado (HTML: ativo).</summary>
        public bool IsLast { get; }

        /// <summary>Há um jogo que dá para continuar.</summary>
        public bool Used => State != null;

        /// <summary>O jogo guardado, só para leitura; null no espaço vazio.</summary>
        public GameState State { get; }

        /// <summary>Quando foi gravado; null nos saves de antes dos três espaços.</summary>
        public DateTimeOffset? SavedAt { get; }

        /// <summary>Há um save que não abre. O jogo novo feito aqui guarda uma cópia dele.</summary>
        public bool Unreadable { get; }
    }
}
