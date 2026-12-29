using System;
using System.Collections.Generic;
using Glasswright.Framework.Picking;
using Glasswright.Framework.Reading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Glasswright.Framework.Input
{
    /// <summary>
    /// Liga o Input System à cena 3D: mouse/toque, setas/direcional e Enter/A passam pelo avanço de leitura (A05) e
    /// pelo dono do clique (A04) antes de chegar aos hotspots. As ações vêm do asset de Input Actions, ligadas no
    /// Inspector; estado e regras chegam por <see cref="Init"/>.
    /// A06 aqui é o mínimo da cena de teste: raycast simples (sem a tolerância em tela) e marcador de foco (sem outline).
    /// </summary>
    public sealed class SceneInputDriver : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        [Header("Input Actions")]
        [SerializeField] private InputActionReference _point;
        [SerializeField] private InputActionReference _click;
        [SerializeField] private InputActionReference _navigate;
        [SerializeField] private InputActionReference _submit;

        [Tooltip("Modo fino do arrasto: Shift ou o botão direito (HTML: GWfino).")]
        [SerializeField] private InputActionReference _fine;

        [Tooltip("UI por cima da cena: o ponteiro sobre um elemento clicável dela não está na cena.")]
        [SerializeField] private UIDocument[] _overlays = Array.Empty<UIDocument>();

        [Tooltip("Inclinação do direcional/analógico que conta como um passo do foco.")]
        [SerializeField, Range(0.2f, 0.9f)] private float _navigateThreshold = 0.5f;

        [SerializeField] private float _maxPickDistance = 100f;

        private readonly List<Vector2> _screen = new List<Vector2>();
        private InputOwner _owner;
        private ReadingAdvance _reading;
        private IReadOnlyList<Hotspot> _hotspots = Array.Empty<Hotspot>();
        private readonly List<Hotspot> _onHotspots = new List<Hotspot>();
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private Func<Hotspot, bool> _isOff;
        private IDisposable _dialogueLayer;
        private Vector2 _lastPointer;
        private bool _navigateHeld;

        // O gesto contínuo (A07): arrastando com o ponteiro ou segurando a tecla.
        private const double NudgeDelay = 0.5, NudgeInterval = 1 / 30.0;
        private ISceneGesture _gesture;
        private IPointerTrack _track;
        private bool _trackPressed;
        private bool _dragging, _holding, _adjusted;
        private double _gestureStart, _nextNudge, _dragAlong, _dragOffset;

        /// <summary>O hotspot com o foco (mouse em cima ou setas), ou null.</summary>
        public Hotspot Focused { get; private set; }

        /// <summary>A câmera da cena, a mesma do clique (a etiqueta do foco se projeta por ela).</summary>
        public Camera Camera => _camera;

        /// <summary>O ponteiro está em cima de um hotspot (HTML: n.over); as setas não mudam isto.</summary>
        public bool PointerOver { get; private set; }

        public event Action<Hotspot> FocusChanged;

        /// <summary>O ponteiro apertou a cena livre, com o raio da câmera (HTML: pointerdown com GWINPUT.cena).</summary>
        public event Action<Ray> ScenePressed;

        public void Init(InputOwner owner, ReadingAdvance reading, IReadOnlyList<Hotspot> hotspots)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            _reading = reading ?? throw new ArgumentNullException(nameof(reading));
            _hotspots = hotspots ?? Array.Empty<Hotspot>();
            foreach (var h in _hotspots) h.SetFocused(false);
        }

        /// <summary>Troca os hotspots que o input enxerga (ex.: ao mudar de cômodo) e solta o foco atual.</summary>
        /// <summary>
        /// A regra das estações desligadas: o mouse passa por elas e as setas as pulam (HTML: off() da estação, filtrado
        /// no picking e no bw). Null liga todas.
        /// </summary>
        public void SetOffRule(Func<Hotspot, bool> isOff) => _isOff = isOff;

        // Fora da lista atual a estação não existe para o input (HTML: lr(n), só os alvos com on()).
        private bool IsOn(Hotspot h) => h != null && IndexOf(h) >= 0 && (_isOff == null || !_isOff(h));

        /// <summary>
        /// O gesto contínuo da estação <see cref="ISceneGesture.Handle"/>, no lugar do clique dela; null tira. Trocar os
        /// hotspots também o tira.
        /// </summary>
        public void SetGesture(ISceneGesture gesture)
        {
            _gesture = gesture;
            _track = gesture as IPointerTrack;
            _dragging = _holding = _trackPressed = false;
        }

        /// <summary>O jogador está segurando ou arrastando o gesto.</summary>
        public bool GestureActive => _dragging || _holding;

        public void SetHotspots(IReadOnlyList<Hotspot> hotspots)
        {
            SetFocus(null);
            PointerOver = false;
            SetGesture(null);
            _hotspots = hotspots ?? Array.Empty<Hotspot>();
            foreach (var h in _hotspots) h.SetFocused(false);
        }

        private void OnEnable()
        {
            foreach (var a in Actions()) a?.action?.Enable();
        }

        private void OnDisable()
        {
            foreach (var a in Actions()) a?.action?.Disable();
        }

        private IEnumerable<InputActionReference> Actions()
        {
            yield return _point;
            yield return _click;
            yield return _navigate;
            yield return _submit;
            yield return _fine;
        }

        private void Update()
        {
            if (_owner == null) return;
            var now = Time.realtimeSinceStartupAsDouble;
            _reading.Tick(now);
            SyncDialogueLayer();
            NoteDevice();

            HandlePointer(now);
            if (_dragging || _holding) HandleNudge(now);
            else HandleNavigate();
            HandleSubmit(now);
            SyncDialogueLayer();
        }

        // A08 · qualquer tecla mostra as teclas e qualquer botão (ou analógico) mostra os do controle, como na bancada do HTML.
        private void NoteDevice()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) _reading.Use(InputVia.Keyboard);
            var pad = Gamepad.current;
            if (pad == null || !pad.wasUpdatedThisFrame) return;
            var controls = pad.allControls;
            for (var i = 0; i < controls.Count; i++)
            {
                if (!(controls[i] is ButtonControl button) || !button.wasPressedThisFrame) continue;
                _reading.Use(InputVia.Gamepad);
                return;
            }
        }

        // A fala modal é uma camada do dono do clique (GWINPUT.topo → "fala").
        private void SyncDialogueLayer()
        {
            var modal = _reading.Active != null && _reading.Active.Modal;
            if (modal && _dialogueLayer == null) _dialogueLayer = _owner.Open(InputLayer.Dialogue);
            else if (!modal && _dialogueLayer != null)
            {
                _dialogueLayer.Dispose();
                _dialogueLayer = null;
            }
        }

        private void HandlePointer(double now)
        {
            if (_point == null || _click == null) return;
            var pos = _point.action.ReadValue<Vector2>();
            var onScene = IsOnScene(pos);
            var click = _click.action;

            if (click.WasPressedThisFrame())
            {
                var via = click.activeControl?.device is Touchscreen ? InputVia.Touch : InputVia.Mouse;
                _reading.PointerDown(via, now);
                _owner.PointerDown(onScene, pos);
                if (_owner.SceneAccepts(onScene)) ScenePressed?.Invoke(_camera.ScreenPointToRay(pos));
                _trackPressed = _track != null && _owner.SceneAccepts(onScene);
                if (_gesture != null && _track == null && !_holding && _owner.SceneAccepts(onScene) && Pick(pos) == _gesture.Handle) BeginDrag(pos, now);
            }
            if (_dragging)
            {
                if (click.WasReleasedThisFrame())
                {
                    // Soltar o arrasto não é um clique na cena (HTML: n.GWsup); a legenda aberta sai com ele.
                    _reading.Click(now);
                    EndGesture(now);
                }
                else Drag(pos);
                _lastPointer = pos;
                return;
            }
            if (click.IsPressed()) _owner.PointerMove(pos, true);
            if (click.WasReleasedThisFrame())
            {
                var consumed = _reading.Click(now);
                SyncDialogueLayer();
                if (!consumed && _owner.SceneClick(onScene, true))
                {
                    var hit = Pick(pos);
                    if (hit != null)
                    {
                        SetFocus(hit);
                        hit.Activate();
                    }
                }
            }

            // O mouse em cima dá o foco, como o hover do HTML; parado, não briga com as setas.
            if (pos != _lastPointer && _owner.SceneAccepts(onScene))
            {
                var hover = Pick(pos);
                PointerOver = hover != null;
                if (hover != null) SetFocus(hover);
            }
            _lastPointer = pos;
            if (!click.IsPressed()) _trackPressed = false;
            if (_track != null && !_holding)
                _track.Track(_camera, pos, _owner.SceneAccepts(onScene), _trackPressed, Time.unscaledDeltaTime);
        }

        private void HandleNavigate()
        {
            if (_navigate == null) return;
            var v = _navigate.action.ReadValue<Vector2>();
            var held = v.magnitude >= _navigateThreshold;
            var step = held && !_navigateHeld;
            _navigateHeld = held;
            if (!step || _owner.Top != null || _hotspots.Count == 0) return;

            // Só as quatro direções das setas (HTML: ArrowLeft/Right/Up/Down).
            var dir = Mathf.Abs(v.x) >= Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0) : new Vector2(0, Mathf.Sign(v.y));
            _screen.Clear();
            _onHotspots.Clear();
            foreach (var h in _hotspots)
            {
                if (!IsOn(h)) continue;
                _onHotspots.Add(h);
                _screen.Add(ToNormalizedScreen(h.AnchorPosition));
            }
            var current = Focused == null ? -1 : _onHotspots.IndexOf(Focused);
            var next = FocusNavigator.Next(_screen, current, dir);
            if (next >= 0) SetFocus(_onHotspots[next]);
        }

        private void BeginDrag(Vector2 pos, double now)
        {
            SetFocus(_gesture.Handle);
            _dragging = true;
            _adjusted = false;
            _gestureStart = now;
            GestureLine(out var a, out var b);
            _dragAlong = LineDrag.Along(a, b, pos);
            _dragOffset = LineDrag.Offset(a, b, pos);
        }

        // HTML: T_ com prog.free, o arrasto relativo nos dois sentidos, com ganho.
        private void Drag(Vector2 pos)
        {
            GestureLine(out var a, out var b);
            var along = LineDrag.Along(a, b, pos);
            if (along == _dragAlong && pos == _lastPointer) return;
            var fine = _fine != null && _fine.action.IsPressed();
            var next = _gesture.Position + (along - _dragAlong) * _gesture.Gain(false, fine);
            _dragAlong = along;
            var px = 1080.0 / Mathf.Max(1, Screen.height);
            _gesture.Move(next, (LineDrag.Offset(a, b, pos) - _dragOffset) * px, Vector2.Distance(a, b) * px);
        }

        private void GestureLine(out Vector2 a, out Vector2 b)
        {
            a = _camera.WorldToScreenPoint(_gesture.LineStart);
            b = _camera.WorldToScreenPoint(_gesture.LineEnd);
        }

        private void EndGesture(double now)
        {
            var gesture = _gesture;
            _dragging = _holding = false;
            gesture?.Release((now - _gestureStart) * 1000, _adjusted);
        }

        // As setas ajustam enquanto se segura, com repetição (HTML: n.key com o keydown repetido).
        private void HandleNudge(double now)
        {
            var v = _navigate != null ? _navigate.action.ReadValue<Vector2>() : Vector2.zero;
            var held = v.magnitude >= _navigateThreshold;
            var step = held && !_navigateHeld;
            _navigateHeld = held;
            if (!held || (!step && now < _nextNudge)) return;
            _nextNudge = now + (step ? NudgeDelay : NudgeInterval);
            _adjusted = true;
            _gesture.Nudge((Mathf.Abs(v.x) >= Mathf.Abs(v.y) ? v.x : v.y) > 0 ? 1 : -1);
        }

        private void HandleSubmit(double now)
        {
            if (_holding)
            {
                if (_submit.action.WasReleasedThisFrame() || !_submit.action.IsPressed()) EndGesture(now);
                else
                    _gesture.Move(_gesture.Position + Time.unscaledDeltaTime / _gesture.HoldSeconds * _gesture.Gain(true, false), 0, 0);
                return;
            }
            if (_submit == null || !_submit.action.WasPressedThisFrame()) return;
            var via = _submit.action.activeControl?.device is Gamepad ? InputVia.Gamepad : InputVia.Keyboard;
            if (_reading.Key(via, now, repeat: false)) return;
            SyncDialogueLayer();
            if (_owner.Top != null || Focused == null || _dragging) return;
            if (_gesture != null && Focused == _gesture.Handle)
            {
                _holding = true;
                _adjusted = false;
                _gestureStart = now;
                return;
            }
            Focused.Activate();
        }

        /// <summary>Leva o foco a uma estação (para os testes).</summary>
        /// <summary>Põe o foco no hotspot (HTML: ua(c, !0), o foco depois de um atalho entre telas, NV.irPara).</summary>
        public void Focus(Hotspot h) => SetFocus(h);

        private void SetFocus(Hotspot h)
        {
            if (h == Focused) return;
            if (Focused != null) Focused.SetFocused(false);
            Focused = h;
            if (h != null) h.SetFocused(true);
            FocusChanged?.Invoke(h);
        }

        private int IndexOf(Hotspot h)
        {
            for (var i = 0; i < _hotspots.Count; i++)
                if (_hotspots[i] == h) return i;
            return -1;
        }

        private Vector2 ToNormalizedScreen(Vector3 world)
        {
            var v = _camera.WorldToViewportPoint(world);
            return new Vector2(v.x * 2 - 1, v.y * 2 - 1);
        }

        private Hotspot Pick(Vector2 screen)
        {
            if (_camera == null) return null;
            // A estação desligada não bloqueia: o raio segue para o que está atrás (HTML: intersectObjects filtrado).
            var n = Physics.RaycastNonAlloc(_camera.ScreenPointToRay(screen), _hits, _maxPickDistance);
            Hotspot best = null;
            var bestDistance = float.MaxValue;
            var blocked = float.MaxValue;
            for (var i = 0; i < n; i++)
            {
                var h = _hits[i].collider.GetComponentInParent<Hotspot>();
                var d = _hits[i].distance;
                if (h != null && !IsOn(h)) continue;
                if (h == null) { if (d < blocked) blocked = d; continue; }
                if (d < bestDistance) { bestDistance = d; best = h; }
            }
            return best != null && bestDistance <= blocked ? best : null;
        }

        private bool IsOnScene(Vector2 screen)
        {
            if (screen.x < 0 || screen.y < 0 || screen.x > Screen.width || screen.y > Screen.height) return false;
            foreach (var doc in _overlays)
            {
                var root = doc != null ? doc.rootVisualElement : null;
                if (root?.panel == null) continue;
                var panelPos = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
                var picked = root.panel.Pick(panelPos);
                if (picked != null && picked != root) return false;
            }
            return true;
        }
    }
}
