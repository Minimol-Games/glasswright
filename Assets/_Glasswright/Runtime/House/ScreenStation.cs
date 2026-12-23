using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// Marca uma estação que abre uma tela 3D (HTML: station.kind = "screen", station.to). Fica no mesmo objeto do
    /// <see cref="Glasswright.Framework.Picking.Hotspot"/>; quem ouve a ativação abre a tela.
    /// </summary>
    public sealed class ScreenStation : MonoBehaviour
    {
        [Tooltip("Id da tela que a estação abre (correio…).")]
        [SerializeField] private string _target;

        public string Target => _target;
    }
}
