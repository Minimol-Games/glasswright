using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M06 · estudo do giro lento da cabeça na loja (House_LookDev). A pessoa fica parada atrás da bancada: a pose
    /// central é o repouso, as poses laterais são os limites do gesto, e um pouco de inclinação para cima e para baixo
    /// acompanha as bordas de cima e de baixo. Só age quando a câmera principal está na posição da pose central, ou
    /// seja, quando a HouseView cortou para a loja; em outro cômodo pausa e guarda o último olhar.
    /// Não disputa a câmera: a HouseView só escreve a pose no corte, e este componente reescreve a rotação depois.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class GwShopHeadLook : MonoBehaviour
    {
        [Tooltip("Câmera do jogo (House_Systems/Main Camera). Ligada na cena.")]
        [SerializeField] private Camera _camera;

        [Header("Poses (lidas dos transforms)")]
        [SerializeField] private Transform _center;
        [SerializeField] private Transform _left;
        [SerializeField] private Transform _right;

        [Header("Bloqueios")]
        [Tooltip("Composition root da casa; o dono do clique é lido dele por reflexão (somente estudo).")]
        [SerializeField] private MonoBehaviour _bootstrap;

        [Tooltip("UI por cima da cena: ponteiro sobre um elemento clicável pausa o giro.")]
        [SerializeField] private UIDocument[] _overlays = Array.Empty<UIDocument>();

        [Header("Resposta")]
        [Tooltip("Liga ou desliga o giro (conforto).")]
        [SerializeField] private bool _enabled = true;

        [SerializeField] private HeadLookMotion.Settings _settings = new HeadLookMotion.Settings();

        [Tooltip("Ação opcional para centralizar. Vazia por padrão para não usar teclas do jogo.")]
        [SerializeField] private InputActionReference _recenter;

        private HeadLookMotion _motion;
        private object _owner;
        private PropertyInfo _ownerTop, _ownerStill;
        private bool _atShop, _ownsStill;
        private float _savedYaw, _savedPitch;

        /// <summary>Somente testes: posição do ponteiro em pixels no lugar do mouse.</summary>
        public Vector2? SimulatedPointer { get; set; }

        /// <summary>Somente testes: ignora a perda de foco do Editor sem foco.</summary>
        public bool IgnoreFocus { get; set; }

        /// <summary>M06.5 · visita em curso: volta ao centro e ignora as bordas até ser liberado.</summary>
        public bool Suspended
        {
            get => _suspended;
            set { if (value && !_suspended) _motion?.Recenter(); _suspended = value; }
        }
        private bool _suspended;

        public float Yaw => _motion?.Yaw ?? 0f;
        public float Pitch => _motion?.Pitch ?? 0f;
        public float YawSpeed => _motion?.YawSpeed ?? 0f;
        public bool AtShop => _atShop;
        public string PauseReason { get; private set; } = "";
        public float MinYaw { get; private set; }
        public float MaxYaw { get; private set; }

        public HeadLookMotion.Settings Settings => _settings;

        private void Awake() => _motion = new HeadLookMotion(_settings);

        private void OnEnable()
        {
            _recenter?.action?.Enable();
            ResolveOwner();
        }

        private void OnDisable()
        {
            _recenter?.action?.Disable();
            ReleaseStill();
            // A HouseView desliga a loja inteira ao trocar de cômodo: guarda o olhar para a volta.
            if (_motion != null && _atShop)
            {
                _savedYaw = _motion.Yaw;
                _savedPitch = _motion.Pitch;
            }
            _atShop = false;
            _motion?.Stop();
        }

        [ContextMenu("Centralizar")]
        public void Recenter() => _motion?.Recenter();

        private void Update()
        {
            if (!Valid()) return;
            var at = Vector3.Distance(_camera.transform.position, _center.position) < 0.01f;
            if (!at)
            {
                if (_atShop)
                {
                    // Saiu da loja: guarda o olhar para restaurar na volta.
                    _savedYaw = _motion.Yaw;
                    _savedPitch = _motion.Pitch;
                    _motion.Stop();
                    ReleaseStill();
                }
                _atShop = false;
                PauseReason = "fora da loja";
                return;
            }
            Limits(out var minYaw, out var maxYaw);
            if (!_atShop)
            {
                _atShop = true;
                _motion.Set(_savedYaw, _savedPitch, minYaw, maxYaw);
            }

            if (_recenter != null && _recenter.action != null && _recenter.action.WasPressedThisFrame()) _motion.Recenter();

            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _motion.Step(dt, _suspended ? null : Pointer(), minYaw, maxYaw);
            if (_suspended) PauseReason = "visita";
            Apply();
            SyncStill();
        }

        // Reaplica depois de tudo: se a HouseView cortou para a loja neste quadro, o quadro já sai no olhar salvo.
        private void LateUpdate()
        {
            if (!Valid() || Vector3.Distance(_camera.transform.position, _center.position) >= 0.01f) return;
            if (!_atShop)
            {
                Limits(out var minYaw, out var maxYaw);
                _atShop = true;
                _motion.Set(_savedYaw, _savedPitch, minYaw, maxYaw);
            }
            Apply();
        }

        // Recria o modelo se a recompilação em Play recarregou o domínio (campo não serializado).
        private bool Valid()
        {
            if (_motion == null) _motion = new HeadLookMotion(_settings);
            return _camera && _center && _left && _right;
        }

        private void Limits(out float min, out float max)
        {
            var c = _center.eulerAngles.y;
            min = Mathf.Min(0f, Mathf.DeltaAngle(c, _left.eulerAngles.y));
            max = Mathf.Max(0f, Mathf.DeltaAngle(c, _right.eulerAngles.y));
            MinYaw = min;
            MaxYaw = max;
        }

        // Interpolação por trecho: centro → ponta esquerda ou centro → ponta direita, preservando o pitch de cada pose.
        private void Apply()
        {
            Limits(out var min, out var max);
            var c = _center.eulerAngles;
            var pc = Mathf.DeltaAngle(0f, c.x);
            float pitch;
            var yaw = _motion.Yaw;
            if (yaw < 0f && min < 0f) pitch = Mathf.Lerp(pc, Mathf.DeltaAngle(0f, _left.eulerAngles.x), yaw / min);
            else if (yaw > 0f && max > 0f) pitch = Mathf.Lerp(pc, Mathf.DeltaAngle(0f, _right.eulerAngles.x), yaw / max);
            else pitch = pc;
            _camera.transform.rotation = Quaternion.Euler(pitch + _motion.Pitch, c.y + yaw, 0f);
        }

        private Vector2? Pointer()
        {
            if (!_enabled) return Pause("desligado");
            if (!IgnoreFocus && !Application.isFocused) return Pause("sem foco");
            Vector2 pos;
            if (SimulatedPointer.HasValue) pos = SimulatedPointer.Value;
            else
            {
                var mouse = Mouse.current;
                if (mouse == null) return Pause("sem mouse");
                if (mouse.leftButton.isPressed || mouse.rightButton.isPressed) return Pause("arraste");
                pos = mouse.position.ReadValue();
            }
            var rect = _camera.pixelRect;
            if (!rect.Contains(pos)) return Pause("fora da câmera");
            if (OwnerTop() != null) return Pause("camada de UI");
            if (OverUi(pos)) return Pause("sobre UI");
            PauseReason = "";
            return new Vector2((pos.x - rect.x) / rect.width, (pos.y - rect.y) / rect.height);
        }

        private Vector2? Pause(string reason)
        {
            PauseReason = reason;
            return null;
        }

        private bool OverUi(Vector2 screen)
        {
            foreach (var doc in _overlays)
            {
                var root = doc != null ? doc.rootVisualElement : null;
                if (root?.panel == null) continue;
                var panelPos = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
                var picked = root.panel.Pick(panelPos);
                if (picked == null || picked == root) continue;
                // Painel transparente que cobre a tela não bloqueia: só controle focável ou área pintada.
                var bg = picked.resolvedStyle.backgroundColor.a > 0.01f || picked.resolvedStyle.backgroundImage.texture != null
                         || picked.resolvedStyle.backgroundImage.vectorImage != null || picked.resolvedStyle.backgroundImage.sprite != null;
                if (picked.focusable || bg) return true;
            }
            return false;
        }

        // Estudo: o dono do clique (InputOwner) é interno ao App. Em produção a câmera recebe o owner por Init.
        private void ResolveOwner()
        {
            if (_owner != null || _bootstrap == null) return;
            var prop = _bootstrap.GetType().GetProperty("Owner", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            _owner = prop?.GetValue(_bootstrap);
            if (_owner == null) return;
            _ownerTop = _owner.GetType().GetProperty("Top");
            _ownerStill = _owner.GetType().GetProperty("CameraStill");
        }

        private object OwnerTop()
        {
            ResolveOwner();
            return _ownerTop?.GetValue(_owner);
        }

        // Câmera em movimento: a cena não aceita clique nem foco por hover (A04, GWINPUT.camOk).
        private void SyncStill()
        {
            if (_ownerStill == null) return;
            if (_motion.Moving)
            {
                _ownerStill.SetValue(_owner, false);
                _ownsStill = true;
            }
            else ReleaseStill();
        }

        private void ReleaseStill()
        {
            if (!_ownsStill || _ownerStill == null) return;
            _ownerStill.SetValue(_owner, true);
            _ownsStill = false;
        }
    }
}
