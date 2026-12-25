namespace Glasswright.Core.Notebook
{
    /// <summary>Uma carta da aba Cartas lidas.</summary>
    public readonly struct NotebookLetter
    {
        public NotebookLetter(NotebookLetterKind kind, string id, int? day)
        {
            Kind = kind;
            Id = id;
            Day = day;
        }

        public NotebookLetterKind Kind { get; }

        /// <summary>A encomenda, ou a carta avulsa; null na da Ada.</summary>
        public string Id { get; }

        /// <summary>O dia da carta; null sem data conhecida.</summary>
        public int? Day { get; }

        /// <summary>A encomenda ligada à carta, ou null.</summary>
        public string OrderId => Kind == NotebookLetterKind.Loose ? null : Id;

        /// <summary>A chave que marca a carta como lida no caderno (HTML: key).</summary>
        public string Key
        {
            get
            {
                switch (Kind)
                {
                    case NotebookLetterKind.Order: return "enc:" + Id;
                    case NotebookLetterKind.Payment: return "pag:" + Id;
                    case NotebookLetterKind.Thanks: return "agr:" + Id;
                    case NotebookLetterKind.Loose: return "car:" + Id;
                    default: return "ada";
                }
            }
        }
    }
}
