namespace Glasswright.UI.Paper
{
    /// <summary>Uma linha do livro-caixa: o dia, o motivo, a quantia com o sinal e o saldo.</summary>
    public sealed class NotebookLedgerRow
    {
        public NotebookLedgerRow(string date, string reason, string amount, string balance, bool spent)
        {
            Date = date;
            Reason = reason;
            Amount = amount;
            Balance = balance;
            Spent = spent;
        }

        public string Date { get; }
        public string Reason { get; }
        public string Amount { get; }
        public string Balance { get; }

        /// <summary>Saída da lata: a quantia em vermelho.</summary>
        public bool Spent { get; }
    }
}
