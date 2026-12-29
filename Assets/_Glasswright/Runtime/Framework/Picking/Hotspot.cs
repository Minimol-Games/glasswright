using System;
using System.Collections.Generic;
using Glasswright.Framework.Reading;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.Framework.Picking
{
    /// <summary>
    /// Um objeto clicável da cena (estação do HTML: obj, verbo, tap). O colisor e o marcador de foco ficam no prefab.
    /// Ativar só avisa quem ouve <see cref="Activated"/>; a regra fica fora da view (CONVENCOES §5).
    /// </summary>
    public sealed class Hotspot : MonoBehaviour
    {
        [Tooltip("Verbo mostrado com o foco ou o mouse em cima (ex.: \"Olhar a mesa\").")]
        [SerializeField] private LocalizedString _verb;

        [Tooltip("Texto que o objeto diz ao ser ativado (cena de teste).")]
        [SerializeField] private LocalizedString _text;

        [Tooltip("Fala (modal) ou legenda (o clique que a fecha segue para a cena).")]
        [SerializeField] private ReadingKind _kind = ReadingKind.Dialogue;

        [Tooltip("Objeto ligado enquanto o hotspot tem o foco (até o outline do A06 chegar).")]
        [SerializeField] private GameObject _focusMarker;

        [Tooltip("Ponto que o foco projeta na tela; vazio usa o próprio transform.")]
        [SerializeField] private Transform _anchor;

        [Header("Etiqueta do foco (HTML: #label)")]
        [Tooltip("Em cima do objeto, no ponto do foco (mapa) ou fixa no rodapé (correio).")]
        [SerializeField] private LabelPlacement _labelPlacement = LabelPlacement.AboveTheObject;

        [Tooltip("Deslocamento a partir do ponto do foco, em % da tela, para a direita e para baixo (HTML: GWmapLbl).")]
        [SerializeField] private Vector2 _labelShift;

        [Tooltip("O objeto que a etiqueta e a moldura seguem, quando este é só a área do clique (HTML: obj e hit); vazio usa o próprio.")]
        [SerializeField] private Transform _shape;

        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Collider> _colliders = new List<Collider>();

        public LabelPlacement LabelPlacement => _labelPlacement;

        public Vector2 LabelShift => _labelShift;

        public event Action<Hotspot> Activated;

        /// <summary>O verbo mudou (o rótulo do foco acompanha).</summary>
        public event Action<Hotspot> VerbChanged;

        public LocalizedString Verb => _verb;

        /// <summary>Troca o verbo (ex.: a carta aberta mostra "Aceitar a encomenda" ou "Guardar no quadro").</summary>
        public void SetVerb(LocalizedString verb)
        {
            if (_verb == verb) return;
            _verb = verb;
            VerbChanged?.Invoke(this);
        }

        public LocalizedString Text => _text;

        public ReadingKind Kind => _kind;

        public Vector3 AnchorPosition => (_anchor != null ? _anchor : transform).position;

        public void SetFocused(bool focused)
        {
            if (_focusMarker != null) _focusMarker.SetActive(focused);
            if (focused) FindShapes();
        }

        /// <summary>
        /// A caixa do que se vê do objeto, sem o marcador de foco e as partículas; sem nada à vista, a do colisor. Vale
        /// para o hotspot com o foco. HTML: GWtightBox, GWpickMeshes.
        /// </summary>
        public bool TryGetVisibleBounds(out Bounds bounds)
        {
            bounds = default;
            var found = false;
            foreach (var r in _renderers)
                if (r != null && r.enabled && r.gameObject.activeInHierarchy) Add(ref bounds, ref found, r.bounds);
            if (found) return true;
            foreach (var c in _colliders)
                if (c != null && c.enabled && c.gameObject.activeInHierarchy) Add(ref bounds, ref found, c.bounds);
            return found;
        }

        private static void Add(ref Bounds bounds, ref bool found, Bounds next)
        {
            if (found) bounds.Encapsulate(next);
            else bounds = next;
            found = true;
        }

        private void FindShapes()
        {
            GetComponentsInChildren(true, _renderers);
            _renderers.RemoveAll(r => r is ParticleSystemRenderer
                || (_focusMarker != null && r.transform.IsChildOf(_focusMarker.transform))
                || r.GetComponentInParent<Hotspot>(true) != this);
            if (_shape != null) _shape.GetComponentsInChildren(true, _renderers);
            GetComponentsInChildren(true, _colliders);
            _colliders.RemoveAll(c => c.GetComponentInParent<Hotspot>(true) != this);
        }

        public void Activate() => Activated?.Invoke(this);
    }
}
