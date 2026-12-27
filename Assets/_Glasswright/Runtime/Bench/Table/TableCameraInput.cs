using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Glasswright.Framework.Input;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D13 · mexe a câmera da mesa pelo Input System, como a bancada do HTML: roda dá zoom no ponteiro (com Ctrl, o
    /// fator da pinça; roda de lado arrasta), arrastar a mesa vazia a desloca, +/− aproximam e afastam no ponteiro,
    /// 0 centraliza; no gamepad, gatilhos e analógico direito dão zoom e L3 centraliza. As ações vêm do mapa Bench
    /// do asset de Input Actions, ligadas no Inspector.
    /// A mesa só é arrastada vazia: onde as peças pegam o ponteiro (<see cref="TablePieceInput"/>), não. Com peça na
    /// mão, a roda é delas (gira a peça, se a rotação estiver ligada). No gamepad, A com o cursor
    /// (<see cref="TableGamepadCursor"/>) na mesa vazia a arrasta, e gatilhos e analógico direito são a roda no
    /// cursor. Sem cursor ligado, o analógico esquerdo arrasta a mesa direto e o zoom é no centro da tela.
    /// </summary>
    public sealed class TableCameraInput : MonoBehaviour, ISuspendable
    {
        // HTML: o Chrome no Windows dá deltaY = 100 por dente da roda.
        private const double BrowserPixelsPerNotch = 100;

        [SerializeField] private TableCameraRig _rig;

        [Tooltip("As peças da mesa; vazio = toda a mesa conta como vazia.")]
        [SerializeField] private TablePieceInput _pieces;

        [Tooltip("O cursor do gamepad; vazio = o analógico esquerdo arrasta a mesa direto.")]
        [SerializeField] private TableGamepadCursor _cursor;

        [Header("Input Actions (mapa Bench)")]
        [SerializeField] private InputActionReference _point;
        [SerializeField] private InputActionReference _press;
        [SerializeField] private InputActionReference _scroll;

        [Tooltip("O botão do meio leva a mesa, mesmo por cima das peças (HTML: button === 1).")]
        [SerializeField] private InputActionReference _panButton;
        [SerializeField] private InputActionReference _modifier;
        [SerializeField] private InputActionReference _zoomIn;
        [SerializeField] private InputActionReference _zoomOut;
        [SerializeField] private InputActionReference _fit;
        [SerializeField] private InputActionReference _padZoomIn;
        [SerializeField] private InputActionReference _padZoomOut;
        [SerializeField] private InputActionReference _padZoomStick;
        [SerializeField] private InputActionReference _padMove;

        [Tooltip("Inverter a roda (HTML: inverter_roda). Na mesa do jogo vem das opções.")]
        [SerializeField] private bool _invertWheel;

        /// <summary>A roda aproxima ao contrário (HTML: controles.inverter_roda).</summary>
        public bool InvertWheel
        {
            get => _invertWheel;
            set => _invertWheel = value;
        }

        private readonly TableDrag _drag = new TableDrag();
        private readonly TablePad _pad = new TablePad();
        private double2 _pointer = new double2(TableLayout.ScreenWidth / 2, TableLayout.ScreenHeight / 2);
        private bool _dragByMiddle;
        private bool _dragByPad;

        private void OnEnable()
        {
            foreach (var a in Actions()) a?.action?.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in Actions()) a?.action?.Disable();
            _drag.End();
        }

        private IEnumerable<InputActionReference> Actions()
        {
            yield return _point;
            yield return _press;
            yield return _scroll;
            yield return _panButton;
            yield return _modifier;
            yield return _zoomIn;
            yield return _zoomOut;
            yield return _fit;
            yield return _padZoomIn;
            yield return _padZoomOut;
            yield return _padZoomStick;
            yield return _padMove;
        }

        /// <summary>A pausa ou as Opções estão por cima (A04).</summary>
        public bool Suspended { get; set; }

        private void Update()
        {
            if (_rig == null || Suspended) return;
            var cam = _rig.Model;
            var pixel = Read<Vector2>(_point);
            var onTable = _rig.Viewport.Contains(new double2(pixel.x, pixel.y));
            _pointer = _rig.ToLogical(pixel);

            // Arrastar a mesa vazia (HTML: Q com Q.vazio, 4 px de limiar).
            var pad = _cursor != null && _cursor.isActiveAndEnabled;
            if (Pressed(_press) && onTable && !Claimed(_pointer))
            {
                _drag.Begin(_pointer);
                _dragByPad = false;
            }

            if (pad && _cursor.PressedThisFrame && !Claimed(_cursor.Position))
            {
                _drag.Begin(_cursor.Position);
                _dragByPad = true;
            }

            if (Pressed(_panButton) && onTable &&
                !(_pieces != null && (_pieces.Soldering || _pieces.OverInterface(_pointer))))
            {
                _drag.Begin(_pointer);
                _dragByPad = false;
                _dragByMiddle = true;
            }

            if (_dragByMiddle ? Released(_panButton) : _dragByPad ? !pad || _cursor.ReleasedThisFrame : Released(_press))
            {
                _drag.End();
                _dragByMiddle = false;
            }
            var pan = _drag.Move(_dragByPad && pad ? _cursor.Position : _pointer);
            if (!pan.Equals(double2.zero)) cam.Pan(pan);

            // Roda (HTML: wheel da mesa): de lado arrasta, senão zoom no ponteiro.
            var scroll = Read<Vector2>(_scroll);
            var holding = _pieces != null && _pieces.Holding;
            if (onTable && scroll != Vector2.zero && !(holding && _pieces.RotatesWithWheel) &&
                !(_pieces != null && _pieces.OverInterface(_pointer)))
            {
                var notch = BrowserPixelsPerNotch / ScrollUnitsPerNotch();
                double dx = -scroll.x * notch, dy = -scroll.y * notch;
                var ctrl = IsHeld(_modifier);
                if (!holding && !ctrl && math.abs(dx) > .5) cam.Pan(new double2(-dx, -dy));
                else if (dy != 0) cam.ZoomAt(_pointer, TableCamera.WheelFactor(dy, ctrl, _invertWheel));
            }

            if (Pressed(_zoomIn)) cam.ZoomAt(_pointer, TableCamera.KeyZoomStep);
            if (Pressed(_zoomOut)) cam.ZoomAt(_pointer, 1 / TableCamera.KeyZoomStep);
            if (Pressed(_fit)) cam.Center(false);

            // Gamepad (HTML: laço do controle): gatilho apertado é valor > 0,5, analógico direito conta além de 0,4.
            var stickY = Read<float>(_padZoomStick);
            // D08 · HTML: na mesa (pintarSelecao), o gatilho esquerdo pinta a seleção e não afasta; afastar é o
            // analógico direito.
            var zoomOut = _pieces == null && Read<float>(_padZoomOut) > .5f;
            var direction = (Read<float>(_padZoomIn) > .5f ? 1 : 0) - (zoomOut ? 1 : 0) +
                            (math.abs(stickY) > .4f ? (int)math.sign(stickY) : 0);
            var dt = Time.unscaledDeltaTime;
            var factor = _pad.ZoomTick(dt, direction, _invertWheel);
            // HTML: os gatilhos mandam a roda no cursor (m7 = t1): com a peça na mão, giram a peça.
            if (factor != 1)
            {
                if (holding && _pieces.RotatesWithWheel) _pieces.WheelRotate();
                else
                    cam.ZoomAt(pad ? _cursor.Position
                        : new double2(TableLayout.ScreenWidth / 2, TableLayout.ScreenHeight / 2), factor);
            }

            if (pad) return;
            // Sem cursor: o analógico leva a mesa para o outro lado, como se o cursor a arrastasse.
            var move = Read<Vector2>(_padMove);
            var velocity = TablePad.StickVelocity(new double2(move.x, -move.y));
            if (!velocity.Equals(double2.zero)) cam.Pan(-velocity * dt);
        }

        private bool Claimed(double2 screen) => _pieces != null && _pieces.Claims(screen);

        // InputSystem: um dente da roda vale 1 no modo uniforme e 120 no modo da plataforma (Windows).
        private static double ScrollUnitsPerNotch() =>
            InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms
                ? 1
                : 120;

        private static T Read<T>(InputActionReference a) where T : struct =>
            a != null && a.action != null ? a.action.ReadValue<T>() : default;

        private static bool Pressed(InputActionReference a) => a != null && a.action != null && a.action.WasPressedThisFrame();

        private static bool Released(InputActionReference a) =>
            a != null && a.action != null && a.action.WasReleasedThisFrame();

        private static bool IsHeld(InputActionReference a) => a != null && a.action != null && a.action.IsPressed();
    }
}
