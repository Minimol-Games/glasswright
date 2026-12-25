using System;
using Glasswright.Core.House;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.House;
using UnityEngine;

namespace Glasswright.App.House
{
    /// <summary>
    /// C17 · dar corda no gramofone: segurar a manivela, com o ponteiro ou com a tecla, ou girá-la em círculo.
    /// HTML: o prog de a.crank (holdMouse e circle).
    /// </summary>
    internal sealed class CrankGesture : ISceneGesture, IPointerTrack
    {
        private readonly CrankWinding _winding = new CrankWinding();
        private readonly GramophoneView _view;
        private readonly Collider _collider;
        private readonly Action _wound;
        private bool _pressed;
        private bool _grabbed;
        private double? _angle;

        /// <param name="wound">A corda está dada.</param>
        public CrankGesture(GramophoneView view, Action wound)
        {
            _view = view;
            _collider = view.CrankSpot.GetComponent<Collider>();
            _wound = wound;
        }

        public Hotspot Handle => _view.CrankSpot;

        // A manivela gira em torno do eixo, não corre por uma linha.
        public Vector3 LineStart => _view.Crank.position;
        public Vector3 LineEnd => _view.Crank.position;

        public double Position => _winding.Progress;
        public double HoldSeconds => CrankWinding.HoldSeconds;

        public double Gain(bool holdingKey, bool fine) => 1;

        public void Move(double position, double offsetPixels, double linePixels)
        {
            _winding.Set(position);
            Show();
        }

        public void Nudge(int direction)
        {
        }

        public void Release(double milliseconds, bool adjusted)
        {
        }

        public void Track(Camera camera, Vector2 pointer, bool onScene, bool pressed, double deltaTime)
        {
            if (pressed && !_pressed)
                _grabbed = _collider.Raycast(camera.ScreenPointToRay(pointer), out _, 100);
            _pressed = pressed;
            if (!pressed || !_grabbed)
            {
                _angle = null;
                return;
            }
            var hand = pointer - (Vector2)camera.WorldToScreenPoint(_view.Crank.position);
            var angle = Math.Atan2(hand.y, hand.x);
            if (_angle is { } before) _winding.Turn(angle - before);
            _angle = angle;
            _winding.Hold(deltaTime);
            Show();
        }

        private void Show()
        {
            _view.TurnCrank(_winding.Rotation);
            if (_winding.IsWound) _wound();
        }
    }
}
