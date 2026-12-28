using UnityEngine;

namespace Glasswright.Framework.Rendering
{
    /// <summary>
    /// C04 · marca a câmera cuja imagem passa pelo tom Neutral (<see cref="NeutralToneFeature"/>): a da casa 3D. A
    /// bancada é um canvas 2D no HTML e fica como está.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class NeutralToneCamera : MonoBehaviour
    {
        /// <summary>A vinheta quente dos cantos (HTML: #gwViw, escondida com body.gwPaper).</summary>
        public bool Vignette { get; set; } = true;
    }
}
