using System;
using System.Collections.Generic;
using Glasswright.Core.Bench.Table;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Glasswright.Bench.Table
{
    /// <summary>
    /// D04 · pega, arrasta e solta as peças da mesa com o mouse, como a bancada do HTML (pointerdown, Q7,
    /// pointermove, A6): o botão esquerdo pega a peça sob o ponteiro (ou a até 14 px de tela) e ela segue o ponteiro
    /// até soltar, quando tenta encaixar; o botão direito ou R gira a peça na mão ou sob o ponteiro, a roda com a
    /// peça na mão gira no máximo a cada 160 ms, e o clique duplo vira a peça. Girar e virar seguem as opções da mesa.
    /// As ações vêm do mapa Bench do asset de Input Actions, ligadas no Inspector; a mesa vem por
    /// <see cref="Init"/>. Sem o cursor virtual do gamepad (A08), o gamepad ainda não pega peças (desvio registrado).
    /// </summary>
    public sealed class TablePieceInput : MonoBehaviour
    {
        [SerializeField] private TableCameraRig _rig;

        [Header("Input Actions (mapa Bench)")]
        [SerializeField] private InputActionReference _point;
        [SerializeField] private InputActionReference _press;
        [SerializeField] private InputActionReference _rotate;
        [SerializeField] private InputActionReference _scroll;

        private readonly PieceClickTiming _timing = new PieceClickTiming();
        private BenchTable _table;

        /// <summary>Alguma peça mudou de lugar, de giro, de face ou de ordem (para redesenhar as soltas).</summary>
        public event Action Changed;

        /// <summary>A mesa que o jogador mexe; null desliga.</summary>
        public void Init(BenchTable table)
        {
            if (_table?.Held != null) _table.Drop();
            _table = table;
        }

        /// <summary>Há peça na mão (HTML: q).</summary>
        public bool Holding => _table?.Held != null;

        /// <summary>A roda gira a peça na mão (rotação ligada); senão, com a peça na mão, ela ainda dá zoom.</summary>
        public bool RotatesWithWheel => _table != null && _table.Setup.Rotation;

        /// <summary>
        /// O ponteiro em <paramref name="screen"/> (px lógicos da tela) é das peças: há peça na mão ou sob ele, e a
        /// mesa não deve ser arrastada (HTML: pointerdown só arrasta a mesa vazia).
        /// </summary>
        public bool Claims(double2 screen)
        {
            if (_table == null || _rig == null) return false;
            if (_table.Held != null) return true;
            var cam = _rig.Model;
            return _table.PieceNear(cam.ScreenToWorld(screen), cam.Zoom) != null;
        }

        private void OnEnable()
        {
            foreach (var a in Actions()) a?.action?.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in Actions()) a?.action?.Disable();
            if (_table?.Held != null)
            {
                _table.Drop();
                Changed?.Invoke();
            }
        }

        private IEnumerable<InputActionReference> Actions()
        {
            yield return _point;
            yield return _press;
            yield return _rotate;
            yield return _scroll;
        }

        private void Update()
        {
            if (_table == null || _rig == null) return;
            var cam = _rig.Model;
            var pixel = Read<Vector2>(_point);
            var onTable = _rig.Viewport.Contains(new double2(pixel.x, pixel.y));
            var screen = _rig.ToLogical(pixel);
            var world = cam.ScreenToWorld(screen);
            var time = Time.unscaledTimeAsDouble;
            var changed = false;

            if (Pressed(_press) && onTable)
            {
                // HTML: dblclick vira a peça sob o ponteiro (pecaEm), com as viradas ligadas.
                if (_timing.Click(time, screen) && _table.Setup.Flips)
                {
                    var under = _table.Held ?? _table.PieceAt(world);
                    if (under != null)
                    {
                        _table.Flip(under);
                        changed = true;
                    }
                }

                if (_table.Held == null)
                {
                    var piece = _table.PieceNear(world, cam.Zoom);
                    if (piece != null)
                    {
                        _table.Grab(piece, world);
                        _timing.NewGrab();
                        changed = true;
                    }
                }
            }

            if (_table.Held != null)
            {
                var before = _table.Held.Position;
                _table.Drag(world, cam);
                changed |= !before.Equals(_table.Held.Position);
            }

            if (Released(_press) && _table.Held != null)
            {
                _table.Drop();
                changed = true;
            }

            // HTML: botão direito ou R giram a peça na mão, ou a do ponteiro, com a rotação ligada.
            if (Pressed(_rotate) && onTable && _table.Setup.Rotation)
            {
                var piece = _table.Held ?? _table.PieceAt(world);
                if (piece != null)
                {
                    _table.Rotate(piece);
                    changed = true;
                }
            }

            // HTML: wheel com q: gira a peça na mão, uma vez a cada 160 ms.
            var scroll = Read<Vector2>(_scroll);
            if (_table.Held != null && _table.Setup.Rotation && scroll.y != 0 && _timing.WheelRotate(time))
            {
                _table.Rotate(_table.Held);
                changed = true;
            }

            if (changed) Changed?.Invoke();
        }

        private static T Read<T>(InputActionReference a) where T : struct =>
            a != null && a.action != null ? a.action.ReadValue<T>() : default;

        private static bool Pressed(InputActionReference a) =>
            a != null && a.action != null && a.action.WasPressedThisFrame();

        private static bool Released(InputActionReference a) =>
            a != null && a.action != null && a.action.WasReleasedThisFrame();
    }
}
