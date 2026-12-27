namespace Glasswright.Core.House
{
    /// <summary>
    /// C12 · qual etiqueta do mapa mostra a ação: a do alfinete sob o ponteiro, ou a que as setas acabaram de escolher,
    /// por 2,5 s. O foco com que o mapa abre não conta. HTML: GWmv.tick (vFoco, vFocoT, quente).
    /// </summary>
    public sealed class MapTagFocus
    {
        public const double SecondsAfterMoving = 2.5;

        private string _last;
        private double _movedAt = double.NegativeInfinity;

        public MapTagFocus(string focusOnOpen) => _last = focusOnOpen;

        /// <summary>O destino com a ação à mostra, ou null.</summary>
        public string Tick(string focus, bool pointerOver, double now)
        {
            if (focus != _last)
            {
                _last = focus;
                _movedAt = now;
            }
            return focus != null && (pointerOver || now - _movedAt < SecondsAfterMoving) ? focus : null;
        }
    }
}
