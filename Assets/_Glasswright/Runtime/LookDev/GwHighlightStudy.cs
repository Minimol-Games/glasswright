using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M06.6 · estudo do realce branco dos clicáveis. O alvo realçado é o que tem o foco real do jogo (A06: mouse em cima
    /// ou setas/controle, pelo SceneInputDriver). Só alvos habilitados; nada durante a visita, com camada de UI aberta
    /// ou para a carta antes da entrega. Inspeção mostra todos os alvos juntos (desligada por padrão; só estudo).
    /// </summary>
    public sealed class GwHighlightStudy : MonoBehaviour
    {
        public enum Variant { Original, Outline, OutlineAndFill }

        [Serializable]
        public sealed class Target
        {
            public string Name;
            [Tooltip("Hotspot que recebe o clique (Framework.Picking.Hotspot).")] public Component Hotspot;
            [Tooltip("Peças que formam a silhueta do alvo lógico.")] public Renderer[] Renderers = Array.Empty<Renderer>();
            [Tooltip("Só depois da entrega do Pell (carta).")] public bool AfterDelivery;
            [NonSerialized] public float Fade;
        }

        public struct Item { public Renderer Renderer; public int SubMeshes; public float Fade; }

        [SerializeField] private Variant _variant = Variant.Outline;
        [Tooltip("Espessura do contorno em px a 1080p (escala com a altura).")]
        [SerializeField, Range(0.5f, 6f)] private float _widthPx = 2f;
        [SerializeField, Range(0f, 1f)] private float _outlineOpacity = 0.8f;
        [Tooltip("Banho branco sobre a área visível (variante B).")]
        [SerializeField, Range(0f, 0.3f)] private float _fillOpacity = 0.08f;
        [SerializeField, Range(0f, 0.5f)] private float _fadeIn = 0.1f;
        [SerializeField, Range(0f, 0.5f)] private float _fadeOut = 0.15f;
        [Tooltip("Indicação curta na carta logo depois da entrega.")]
        [SerializeField] private bool _deliveryCue = true;
        [SerializeField, Range(0f, 2f)] private float _deliveryCueSeconds = 0.6f;
        [Tooltip("Movimento reduzido: troca imediata, sem indicação inicial.")]
        [SerializeField] private bool _reducedMotion;
        [Tooltip("Inspeção artística: mostra todos os alvos habilitados juntos. Desligar antes de avaliar.")]
        [SerializeField] private bool _inspectAll;
        [SerializeField] private Target[] _targets = Array.Empty<Target>();

        [Header("Ligações (cena)")]
        [SerializeField] private Camera _camera;
        [Tooltip("SceneInputDriver da casa (foco A06).")]
        [SerializeField] private MonoBehaviour _inputDriver;
        [Tooltip("Composition root da casa (dono do clique).")]
        [SerializeField] private MonoBehaviour _bootstrap;
        [SerializeField] private GwPellVisit _visit;

        private readonly List<Item> _items = new List<Item>(256);
        private PropertyInfo _focusedProp;
        private object _owner;
        private PropertyInfo _topProp;
        private bool _delivered;
        private float _cue;

        public static GwHighlightStudy Active { get; private set; }
        public IReadOnlyList<Item> Items => _items;
        public float WidthPx => _widthPx;
        public float OutlineOpacity => _variant == Variant.Original ? 0f : _outlineOpacity;
        public float FillOpacity => _variant == Variant.OutlineAndFill ? _fillOpacity : 0f;
        public Variant CurrentVariant { get => _variant; set => _variant = value; }
        public bool InspectAll { get => _inspectAll; set => _inspectAll = value; }
        public bool ReducedMotion { get => _reducedMotion; set => _reducedMotion = value; }
        /// <summary>Somente testes e capturas: força o foco num alvo (nome) em vez do foco do jogo.</summary>
        public string SimulatedFocus { get; set; }
        public string State { get; private set; } = "";

        public bool HasWork(Camera cam) => isActiveAndEnabled && cam == _camera && _variant != Variant.Original && _items.Count > 0;

        private void OnEnable() => Active = this;

        private void OnDisable()
        {
            if (Active == this) Active = null;
            foreach (var t in _targets) t.Fade = 0f;
            _items.Clear();
        }

        private void Update()
        {
            var dt = Time.unscaledDeltaTime;
            var focused = Focused();
            var blocked = (_visit != null && _visit.Playing) || TopLayerOpen();

            var deliveredNow = _visit == null || (!_visit.Playing && _visit.Frame >= 359.5f);
            if (deliveredNow && !_delivered && _deliveryCue && !_reducedMotion) _cue = _deliveryCueSeconds;
            _delivered = deliveredNow;
            _cue = Mathf.Max(0f, _cue - dt);

            _items.Clear();
            var shown = "";
            foreach (var t in _targets)
            {
                var available = (!t.AfterDelivery || _delivered) && (t.Hotspot == null || t.Hotspot.gameObject.activeInHierarchy);
                var isFocus = !string.IsNullOrEmpty(SimulatedFocus) ? SimulatedFocus == t.Name : t.Hotspot != null && ReferenceEquals(focused, t.Hotspot);
                var cue = t.AfterDelivery && _cue > 0f;
                var want = _variant != Variant.Original && available && !blocked && (isFocus || _inspectAll || cue) ? 1f : 0f;

                if (_reducedMotion) t.Fade = want;
                else
                {
                    var rate = want > t.Fade ? (_fadeIn > 0f ? dt / _fadeIn : 1f) : (_fadeOut > 0f ? dt / _fadeOut : 1f);
                    t.Fade = Mathf.MoveTowards(t.Fade, want, rate);
                }
                if (t.Fade <= 0.001f) continue;
                shown += (shown.Length > 0 ? ", " : "") + t.Name;
                foreach (var r in t.Renderers)
                {
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    _items.Add(new Item { Renderer = r, SubMeshes = SubMeshCount(r), Fade = t.Fade });
                }
            }
            State = blocked ? "bloqueado" : shown.Length > 0 ? shown : "nenhum";
        }

        private static int SubMeshCount(Renderer r)
        {
            if (r is SkinnedMeshRenderer s) return s.sharedMesh != null ? s.sharedMesh.subMeshCount : 0;
            return r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null ? f.sharedMesh.subMeshCount : 0;
        }

        private object Focused()
        {
            if (_inputDriver == null) return null;
            _focusedProp ??= _inputDriver.GetType().GetProperty("Focused", BindingFlags.Instance | BindingFlags.Public);
            return _focusedProp?.GetValue(_inputDriver);
        }

        private bool TopLayerOpen()
        {
            if (_bootstrap == null) return false;
            _owner ??= _bootstrap.GetType().GetProperty("Owner", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(_bootstrap);
            if (_owner == null) return false;
            _topProp ??= _owner.GetType().GetProperty("Top");
            return _topProp?.GetValue(_owner) != null;
        }
    }
}
