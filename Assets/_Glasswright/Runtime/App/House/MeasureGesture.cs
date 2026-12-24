using System;
using Glasswright.Core.House;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.House;
using UnityEngine;

namespace Glasswright.App.House
{
    /// <summary>C09 · puxar o instrumento: o gesto da cena (A07) sobre a sessão de medição (HTML: GWprog).</summary>
    internal sealed class MeasureGesture : ISceneGesture
    {
        private readonly MeasureSession _session;
        private readonly MeasureView _view;
        private readonly Action<double> _moved;
        private readonly Action<MeasureResult> _released;

        /// <param name="moved">Redesenha o instrumento, com a inclinação da fita em radianos.</param>
        /// <param name="released">A mão soltou.</param>
        public MeasureGesture(MeasureSession session, MeasureView view, Action<double> moved, Action<MeasureResult> released)
        {
            _session = session;
            _view = view;
            _moved = moved;
            _released = released;
        }

        public Hotspot Handle => _view.Spot(_session.Current.Tool);
        public Vector3 LineStart => _view.LinePoint(_session.Current.Kind, end: false);
        public Vector3 LineEnd => _view.LinePoint(_session.Current.Kind, end: true);
        public double Position => _session.Position;
        public double HoldSeconds => _session.HoldSeconds;

        public double Gain(bool holdingKey, bool fine) => _session.Gain(_session.Position, holdingKey, fine);

        public void Move(double position, double offsetPixels, double linePixels)
        {
            var tilt = _session.TiltFor(offsetPixels, linePixels, position);
            _session.Pull(position, tilt);
            _moved(tilt);
        }

        public void Nudge(int direction)
        {
            _session.Nudge(direction);
            _moved(0);
        }

        public void Release(double milliseconds, bool adjusted) => _released(_session.Release(milliseconds, adjusted));
    }
}
