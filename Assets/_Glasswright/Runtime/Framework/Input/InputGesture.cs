using UnityEngine;

namespace Glasswright.Framework.Input
{
    /// <summary>Um gesto, do aperto ao soltar (GWINPUT.gesto): o que valia no aperto vale até o fim.</summary>
    public sealed class InputGesture
    {
        public InputGesture(bool scene, InputLayer? layer, bool cameraStill, Vector2 start)
        {
            Scene = scene;
            Layer = layer;
            CameraStill = cameraStill;
            Start = start;
        }

        /// <summary>O aperto começou limpo na cena: no canvas, sem camada e com a câmera parada.</summary>
        public bool Scene { get; }

        /// <summary>A camada que era o topo no aperto.</summary>
        public InputLayer? Layer { get; }

        public bool CameraStill { get; }

        public Vector2 Start { get; }

        /// <summary>Andou mais de 14 px com o botão apertado: é arrasto, não clique.</summary>
        public bool Drag { get; internal set; }
    }
}
