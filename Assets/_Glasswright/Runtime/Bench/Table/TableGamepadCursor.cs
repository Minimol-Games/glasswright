using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Input;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D04, A08 · o cursor virtual do gamepad na mesa (HTML: laço do controle com t1): o analógico esquerdo o leva
    /// (<see cref="TableCursor"/>) e A é o botão dele, como o esquerdo do mouse. Roda antes das entradas da mesa
    /// (<see cref="TablePieceInput"/>, <see cref="TableCameraInput"/>), que o leem no mesmo quadro. As ações vêm do
    /// mapa Bench, ligadas no Inspector.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class TableGamepadCursor : MonoBehaviour, IVirtualCursor, ISuspendable
    {
        [SerializeField] private TableCameraRig _rig;

        [Header("Input Actions (mapa Bench)")]
        [SerializeField] private InputActionReference _move;
        [SerializeField] private InputActionReference _press;

        /// <summary>O cursor (posição na tela lógica, visível).</summary>
        public TableCursor Model { get; } = new TableCursor();

        /// <summary>Onde o cursor está, em px da tela lógica.</summary>
        public double2 Position => Model.Position;

        /// <summary>O cursor andou neste quadro (HTML: pointermove a partir do cursor).</summary>
        public bool MovedThisFrame { get; private set; }

        public bool PressedThisFrame { get; private set; }
        public bool ReleasedThisFrame { get; private set; }
        public bool Pressed { get; private set; }

        public bool Visible => Model.Visible && Gamepad.current is { enabled: true };

        public Vector2 ScreenPixel
        {
            get
            {
                if (_rig == null) return Vector2.zero;
                var v = _rig.Viewport;
                var p = Model.Position;
                return new Vector2((float)(v.Rect.x * v.Width + p.x * v.Scale),
                    (float)(v.Rect.y * v.Height + (TableLayout.ScreenHeight - p.y) * v.Scale));
            }
        }

        public float PixelScale => _rig != null ? (float)_rig.Viewport.Scale : 1;

        private void OnEnable()
        {
            foreach (var a in Actions()) a?.action?.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in Actions()) a?.action?.Disable();
            Pressed = false;
        }

        private IEnumerable<InputActionReference> Actions()
        {
            yield return _move;
            yield return _press;
        }

        /// <summary>A pausa ou as Opções estão por cima (A04).</summary>
        public bool Suspended { get; set; }

        private void Update()
        {
            if (Suspended) return;
            var stick = _move != null && _move.action != null ? _move.action.ReadValue<Vector2>() : Vector2.zero;
            // O analógico tem y para cima; a tela lógica, para baixo.
            MovedThisFrame = Model.Move(new double2(stick.x, -stick.y), Time.unscaledDeltaTime);
            var action = _press != null ? _press.action : null;
            PressedThisFrame = action != null && action.WasPressedThisFrame();
            ReleasedThisFrame = action != null && action.WasReleasedThisFrame();
            if (PressedThisFrame)
            {
                Pressed = true;
                Model.Show();
            }

            if (ReleasedThisFrame) Pressed = false;
        }
    }
}
