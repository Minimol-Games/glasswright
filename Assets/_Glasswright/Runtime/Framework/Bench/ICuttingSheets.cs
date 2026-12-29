using Glasswright.Core.Bench.Cuts;
using UnityEngine;

namespace Glasswright.Framework.Bench
{
    /// <summary>
    /// D02 · as folhas de vidro da mesa de corte, pintadas pela bancada e mostradas pela tela da UI (HTML: textura(fm, oi,
    /// w, h), com o cache tex).
    /// </summary>
    public interface ICuttingSheets
    {
        /// <summary>
        /// A folha <paramref name="option"/> da família em px; a mesma textura a cada pedido igual. É de quem a pintou.
        /// </summary>
        Texture Sheet(ColorFamily family, int option, int width, int height);
    }
}
