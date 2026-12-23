using System;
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
        }

        public void Activate() => Activated?.Invoke(this);
    }
}
