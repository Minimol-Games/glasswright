namespace Glasswright.UI.Paper
{
    /// <summary>Um dos oito passos da trilha de uma encomenda (HTML: .steps span).</summary>
    public readonly struct NotebookStepMark
    {
        public NotebookStepMark(string name, bool done, bool current)
        {
            Name = name;
            Done = done;
            Current = current;
        }

        public string Name { get; }
        public bool Done { get; }
        public bool Current { get; }
    }
}
