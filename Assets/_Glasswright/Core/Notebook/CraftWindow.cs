namespace Glasswright.Core.Notebook
{
    /// <summary>Como cada encomenda da demo aparece em "Janelas feitas" (HTML: SCR.cad pgOfi, .thumb).</summary>
    public enum CraftWindow
    {
        /// <summary>Ainda não chegou: "?", sem o nome.</summary>
        Unseen,

        /// <summary>Chegou e não está em andamento: "nova".</summary>
        New,

        /// <summary>A encomenda em andamento: "em obra".</summary>
        Working,

        /// <summary>Entregue: a miniatura do vitral.</summary>
        Done,
    }
}
