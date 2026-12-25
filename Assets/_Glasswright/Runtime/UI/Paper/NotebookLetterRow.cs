namespace Glasswright.UI.Paper
{
    /// <summary>Uma linha da lista de cartas: a posição, quem escreveu, o assunto, a data e a marca de nova.</summary>
    public sealed class NotebookLetterRow
    {
        public NotebookLetterRow(int index, string from, string subject, string date, bool isNew)
        {
            Index = index;
            From = from;
            Subject = subject;
            Date = date;
            IsNew = isNew;
        }

        public int Index { get; }
        public string From { get; }
        public string Subject { get; }
        public string Date { get; }
        public bool IsNew { get; }
    }
}
