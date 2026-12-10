namespace Glasswright.Core.Bench.Tools
{
    /// <summary>
    /// D08 · a opção de uma ferramenta da loja (HTML: mesa.lupa, mesa.localizador, mesa.bandejas): sempre, só se
    /// comprada, ou nunca (HTML: disponivel, "ligad…", "comprad…", o resto).
    /// </summary>
    public enum ToolAccess
    {
        Always,
        Bought,
        Never,
    }
}
