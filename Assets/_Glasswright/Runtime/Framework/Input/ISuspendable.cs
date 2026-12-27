namespace Glasswright.Framework.Input
{
    /// <summary>A04 · quem lê teclas, ponteiro ou gamepad por conta própria e para enquanto outra tela está por cima.</summary>
    public interface ISuspendable
    {
        bool Suspended { get; set; }
    }
}
