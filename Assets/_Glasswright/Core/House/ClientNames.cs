namespace Glasswright.Core.House
{
    /// <summary>Nomes dos clientes nas falas (HTML: NV.primeiro).</summary>
    public static class ClientNames
    {
        /// <summary>
        /// O primeiro nome: a 1ª palavra do nome, salvo quando ela é um artigo (La, Las, Los, El, The), que fica com o
        /// nome inteiro (HTML: NV.primeiro).
        /// </summary>
        public static string First(string name)
        {
            name ??= "";
            var space = name.IndexOf(' ');
            var w = space < 0 ? name : name.Substring(0, space);
            return w == "La" || w == "Las" || w == "Los" || w == "El" || w == "The" ? name : w;
        }
    }
}
