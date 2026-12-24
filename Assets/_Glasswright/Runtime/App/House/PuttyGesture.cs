using System;
using Glasswright.Core.House;
using Glasswright.Framework.Input;
using Glasswright.Framework.Picking;
using Glasswright.House;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.App.House
{
    /// <summary>
    /// C10 · passar a massa: com o ponteiro a faca segue a mão pela borda do vidro; segurando a tecla ela anda sozinha,
    /// um quarto de volta por vez. HTML: o prog de n.hM e o n.fx da massa.
    /// </summary>
    internal sealed class PuttyGesture : ISceneGesture, IPointerTrack
    {
        // HTML: NS, os pontos do contorno projetados na tela.
        private const int ScreenPoints = 96;

        // HTML: release(k, ms), menos que isto é um toque e não um gesto.
        private const double TapMilliseconds = 300;

        private const float OnTheBead = 0.03f;
        private const float Hovering = 0.07f;

        private readonly InstallSession _session;
        private readonly InstallView _view;
        private readonly Action _changed;
        private readonly Action _tapped;
        private readonly double2[] _screen = new double2[ScreenPoints];
        private bool _pressed;

        /// <param name="changed">Entrou massa no caixilho.</param>
        /// <param name="tapped">Foi só um toque: falta dizer o gesto.</param>
        public PuttyGesture(InstallSession session, InstallView view, Action changed, Action tapped)
        {
            _session = session;
            _view = view;
            _changed = changed;
            _tapped = tapped;
        }

        private PuttyKnife Knife => _session.Knife;

        /// <summary>O último aperto do ponteiro chegou a pegar a borda.</summary>
        public bool TouchedEdge { get; private set; }

        public Hotspot Handle => _view.PuttySpot;

        // A tecla não segue uma linha da cena.
        public Vector3 LineStart => Vector3.zero;
        public Vector3 LineEnd => Vector3.zero;

        public double Position => Knife.Held;
        public double HoldSeconds => PuttyKnife.HoldSeconds;

        public double Gain(bool holdingKey, bool fine) => 1;

        public void Move(double position, double offsetPixels, double linePixels)
        {
            var before = Knife.Held;
            var held = Knife.Hold(position);
            _view.Knife.Place(_view.Outline, math.min(held, 0.999), 1, 0.3, OnTheBead);
            if (held > before) _changed();
        }

        public void Nudge(int direction)
        {
        }

        public void Release(double milliseconds, bool adjusted)
        {
            Knife.ReleaseHold();
            _view.Knife.Hide();
            if (milliseconds < TapMilliseconds) _tapped();
        }

        public void Track(Camera camera, Vector2 pointer, bool onScene, bool pressed, double deltaTime)
        {
            var window = Project(camera, out var pixels);
            var mouse = new double2(pointer.x, pointer.y) * pixels;
            var nearest = PuttyOutline.Nearest(_screen, mouse, out var distance);
            if (pressed && !_pressed) TouchedEdge = false;
            _pressed = pressed;
            if (!pressed)
            {
                Knife.Release();
                // HTML: a faca já aparece sobre o caixilho quando o mouse chega perto.
                if (onScene && distance <= PuttyKnife.GrabDistance(window)) _view.Knife.Place(_view.Outline, nearest, 1, 0, Hovering);
                else _view.Knife.Hide();
                return;
            }
            var before = Knife.Position;
            var was = Knife.Attached;
            Knife.Follow(nearest, distance, window, deltaTime);
            if (!Knife.Attached)
            {
                _view.Knife.Hide();
                return;
            }
            TouchedEdge = true;
            _view.Knife.Place(_view.Outline, Knife.Position, Knife.Direction, Knife.Speed / 0.6, OnTheBead);
            if (!was || Knife.Position != before) _changed();
        }

        // O contorno na tela, em px da referência de 1080 de altura; devolve o menor lado da janela (HTML: menor).
        private double Project(Camera camera, out double pixels)
        {
            pixels = 1080.0 / math.max(1, Screen.height);
            var min = new double2(double.PositiveInfinity);
            var max = new double2(double.NegativeInfinity);
            for (var i = 0; i < ScreenPoints; i++)
            {
                var p = camera.WorldToScreenPoint(_view.PuttyPoint(i * PuttyBead.Rings / ScreenPoints));
                _screen[i] = new double2(p.x, p.y) * pixels;
                min = math.min(min, _screen[i]);
                max = math.max(max, _screen[i]);
            }
            return math.cmin(max - min);
        }
    }
}
