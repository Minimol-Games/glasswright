using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M06.5 · estudo visual da visita do Sr. Pell (C18) na variante da loja: porta, caminhada com peso, três poses,
    /// balões, carta desenhada que vira envelope 3D e pousa na bancada, saída. Uma única linha de tempo em quadros de
    /// 24 fps, avançada pelo tempo real (independe do frame rate). As fibras na luz têm ciclo próprio de 360 quadros.
    /// Estudo: não grava progresso nem dispara eventos de entrega; repetir só repete o visual.
    /// </summary>
    public sealed class GwPellVisit : MonoBehaviour
    {
        [SerializeField] private PellVisitData _data;

        [Header("Atores (filhos desta raiz, alinhada ao LookDev_Model)")]
        [Tooltip("Mesma ordem de PellVisitData.Planes.")]
        [SerializeField] private Transform[] _planes = Array.Empty<Transform>();
        [Tooltip("Mesma ordem de PellVisitData.LetterPieces.")]
        [SerializeField] private Transform[] _letterPieces = Array.Empty<Transform>();
        [SerializeField] private Transform _letterRoot;
        [Tooltip("Peças da folha da porta no modelo da loja (filhas da dobradiça no Blender).")]
        [SerializeField] private Transform[] _doorPieces = Array.Empty<Transform>();
        [SerializeField] private SkinnedMeshRenderer _fibers;

        [Header("Ligações (cena)")]
        [SerializeField] private Camera _camera;
        [SerializeField] private GwShopHeadLook _headLook;
        [Tooltip("Composition root da casa; a camada de diálogo do dono do clique é aberta por reflexão (estudo).")]
        [SerializeField] private MonoBehaviour _bootstrap;
        [SerializeField] private UIDocument _balloon;

        [Header("Reprodução")]
        [Tooltip("Toca a visita ao entrar em Play.")]
        [SerializeField] private bool _autoPlay = true;
        [Tooltip("Segundos antes de começar, depois de entrar em Play.")]
        [SerializeField, Range(0f, 5f)] private float _delay = 1f;
        [Tooltip("Movimento reduzido (A10): sem balanço do corpo e sem o voo da carta; falas e estado final iguais.")]
        [SerializeField] private bool _reducedMotion;
        [SerializeField, Range(0.25f, 2f)] private float _speed = 1f;
        [SerializeField] private bool _animateFibers = true;

        [Tooltip("Pose de repouso das peças da porta no espaço desta raiz (gravada pelo montador; sobrevive a recarga de código).")]
        [SerializeField, HideInInspector] private Matrix4x4[] _doorRest = Array.Empty<Matrix4x4>();
        private Matrix4x4 _doorRestInv;
        private float _frame = 1f, _fiberFrame, _wait = -1f;
        private bool _playing;
        private IDisposable _layer;
        private VisualElement _bubble;
        private Label _text;

        /// <summary>Somente testes: ignora a perda de foco do Editor sem foco.</summary>
        public bool IgnoreFocus { get; set; }

        public float Frame => _frame;
        /// <summary>Tempo real (s) desde o último Play, para medir a duração.</summary>
        public float Elapsed => _playing || _finishedAt > 0f ? (_playing ? Time.realtimeSinceStartup : _finishedAt) - _startedAt : 0f;
        private float _startedAt, _finishedAt;
        public bool Playing => _playing;
        public bool ReducedMotion { get => _reducedMotion; set => _reducedMotion = value; }
        public string Speech => _text != null && _bubble != null && _bubble.style.display == DisplayStyle.Flex ? _text.text : "";

        private void Awake()
        {
            // Pose de repouso das peças da porta, no espaço desta raiz (o mesmo do modelo da loja).
            if (_doorRest.Length != _doorPieces.Length) CaptureDoorRest();

        }

        /// <summary>Grava a pose atual das peças da porta como repouso (porta fechada). Chamado pelo montador no Editor.</summary>
        public void CaptureDoorRest()
        {
            _doorRest = new Matrix4x4[_doorPieces.Length];
            for (var i = 0; i < _doorPieces.Length; i++)
                _doorRest[i] = transform.worldToLocalMatrix * _doorPieces[i].localToWorldMatrix;
        }

        private void OnEnable()
        {
            if (_data != null && _data.Door.Length > 0) _doorRestInv = _data.Door[0].inverse;
            if (_balloon != null)
            {
                _bubble = _balloon.rootVisualElement?.Q("balao");
                _text = _balloon.rootVisualElement?.Q<Label>("texto");
            }
            Apply(1f);
            if (_autoPlay && Application.isPlaying) _wait = _delay;
        }

        private void OnDisable() => Release();

        [ContextMenu("Tocar visita")]
        public void Play()
        {
            if (_data == null) return;
            _frame = 1f;
            _playing = true;
            _startedAt = Time.realtimeSinceStartup; _finishedAt = 0f;
            _wait = -1f;
            if (_headLook != null) _headLook.Suspended = true;
            OpenLayer();
            Apply(_frame);
        }

        [ContextMenu("Pular visita")]
        public void Skip()
        {
            if (_data == null) return;
            _frame = _data.LastFrame;
            Apply(_frame);
            Finish();
        }

        /// <summary>Estudo e capturas: posiciona a visita num quadro sem tocar.</summary>
        public void Seek(float frame)
        {
            _playing = false;
            _wait = -1f;
            _frame = Mathf.Clamp(frame, 1f, _data.LastFrame);
            Apply(_frame);
            Release();
        }

        private void Update()
        {
            if (_data == null) return;
            var focused = IgnoreFocus || Application.isFocused;
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_animateFibers && _fibers != null && focused) AnimateFibers(dt);
            if (_wait >= 0f)
            {
                _wait -= dt;
                if (_wait < 0f) Play();
            }
            if (!_playing || !focused) return;
            _frame += dt * _data.Fps * _speed;
            if (_frame >= _data.LastFrame)
            {
                _frame = _data.LastFrame;
                Apply(_frame);
                Finish();
                return;
            }
            Apply(_frame);
        }

        private void LateUpdate()
        {
            if (_data != null && _bubble != null && _bubble.style.display == DisplayStyle.Flex) PlaceBubble(_frame);
        }

        private void Finish()
        {
            if (_playing) _finishedAt = Time.realtimeSinceStartup;
            _playing = false;
            Release();
        }

        private void Release()
        {
            _layer?.Dispose();
            _layer = null;
            if (_headLook != null) _headLook.Suspended = false;
        }

        // ------------------------------------------------------------------ quadro
        private void Apply(float frame)
        {
            if (_data == null || _data.FrameCount == 0) return;
            var i = Mathf.Clamp(Mathf.FloorToInt(frame) - 1, 0, _data.FrameCount - 1);
            var j = Mathf.Min(i + 1, _data.FrameCount - 1);
            var k = Mathf.Clamp01(frame - 1 - i);

            // Pell: passos → peso → plano. A troca de pose é instantânea (plano com escala zero fica oculto).
            var steps = Lerp(_data.Steps[i], _data.Steps[j], k);
            var weight = _reducedMotion ? Matrix4x4.identity : Lerp(_data.WeightRel[i], _data.WeightRel[j], k);
            for (var p = 0; p < _planes.Length && p < _data.Planes.Length; p++)
            {
                var rel = _data.Planes[p].Frames[i];
                var visible = rel.lossyScale.sqrMagnitude > 1e-6f;
                _planes[p].gameObject.SetActive(visible);
                if (visible) Set(_planes[p], steps * weight * rel);
            }

            // Porta: a folha gira em torno da dobradiça; as peças acompanham a matriz da dobradiça.
            if (_doorRest.Length != _doorPieces.Length) return;
            var door = Lerp(_data.Door[i], _data.Door[j], k) * _doorRestInv;
            for (var d = 0; d < _doorPieces.Length; d++) SetWorld(_doorPieces[d], door * _doorRest[d]);

            // Carta: aparece na mão no quadro 214, voa e fica sobre os papéis da bancada.
            var shown = frame >= _data.LetterAppears;
            if (_letterRoot != null) _letterRoot.gameObject.SetActive(shown);
            if (shown)
            {
                var useFinal = _reducedMotion && frame < _data.LetterLands;
                var li = useFinal ? _data.FrameCount - 1 : i;
                var lj = useFinal ? _data.FrameCount - 1 : j;
                Set(_letterRoot, Lerp(_data.Letter[li], _data.Letter[lj], useFinal ? 0f : k));
                for (var p = 0; p < _letterPieces.Length && p < _data.LetterPieces.Length; p++)
                    Set(_letterPieces[p], _data.LetterPieces[p].Frames[li], true);
            }

            UpdateSpeech(frame);
        }

        private void AnimateFibers(float dt)
        {
            var n = _data.FiberKeys;
            if (n == 0) return;
            _fiberFrame = (_fiberFrame + dt * _data.Fps) % 360f;
            var i = Mathf.FloorToInt(_fiberFrame);
            var k = _fiberFrame - i;
            var j = i + 1; // o quadro 361 fecha o ciclo
            for (var s = 0; s < n && s < _fibers.sharedMesh.blendShapeCount; s++)
                _fibers.SetBlendShapeWeight(s, 100f * Mathf.Lerp(_data.FiberWeights[i * n + s], _data.FiberWeights[j * n + s], k));
        }

        // ------------------------------------------------------------------ falas
        private void UpdateSpeech(float frame)
        {
            if (_bubble == null) return;
            PellVisitData.Line line = null;
            var f = Mathf.FloorToInt(frame);
            foreach (var l in _data.Lines)
                if (f >= l.Start && f <= l.End) { line = l; break; }
            var show = line != null && (_playing || f < _data.LastFrame);
            _bubble.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (!show) return;
            _text.text = line.Text;
            _bubble.userData = line;
        }

        private void PlaceBubble(float frame)
        {
            var cam = _camera != null ? _camera : Camera.main;
            if (cam == null || _bubble.panel == null) return;
            var line = _bubble.userData as PellVisitData.Line;
            Vector3 anchor;
            if (line != null && line.AtDoor && _doorPieces.Length > 0) anchor = Bounds(_doorPieces).center + Vector3.up * 0.55f;
            else
            {
                var r = ActivePlane();
                if (r == null) return;
                var b = r.bounds;
                anchor = new Vector3(b.center.x, b.max.y, b.center.z);
            }
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(_bubble.panel, anchor, cam);
            var root = _bubble.panel.visualTree.layout;
            var w = _bubble.layout.width;
            var h = _bubble.layout.height;
            if (float.IsNaN(w) || float.IsNaN(h)) return;
            var x = Mathf.Clamp(p.x - w * 0.5f, 16f, root.width - w - 16f);
            var y = Mathf.Clamp(p.y - h - 18f, 16f, root.height - h - 16f);
            _bubble.style.left = x;
            _bubble.style.top = y;
        }

        private Renderer ActivePlane()
        {
            foreach (var t in _planes)
                if (t.gameObject.activeSelf) return t.GetComponent<Renderer>();
            return null;
        }

        private static Bounds Bounds(Transform[] ts)
        {
            var b = new Bounds(ts[0].position, Vector3.zero);
            foreach (var t in ts)
                if (t.TryGetComponent<Renderer>(out var r)) b.Encapsulate(r.bounds);
            return b;
        }

        // ------------------------------------------------------------------ camada de input (estudo)
        private void OpenLayer()
        {
            if (_layer != null || _bootstrap == null) return;
            var owner = _bootstrap.GetType().GetProperty("Owner", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(_bootstrap);
            if (owner == null) return;
            var layerType = owner.GetType().Assembly.GetType("Glasswright.Framework.Input.InputLayer");
            var open = owner.GetType().GetMethod("Open");
            if (layerType == null || open == null) return;
            _layer = open.Invoke(owner, new[] { Enum.Parse(layerType, "Dialogue") }) as IDisposable;
        }

        // ------------------------------------------------------------------ matrizes
        private static Matrix4x4 Lerp(Matrix4x4 a, Matrix4x4 b, float k)
        {
            if (k <= 0f) return a;
            return Matrix4x4.TRS(Vector3.Lerp(a.GetColumn(3), b.GetColumn(3), k), Quaternion.Slerp(a.rotation, b.rotation, k),
                Vector3.Lerp(a.lossyScale, b.lossyScale, k));
        }

        private static void Set(Transform t, Matrix4x4 m, bool local = false)
        {
            if (local)
            {
                t.localPosition = m.GetColumn(3);
                t.localRotation = m.rotation;
                t.localScale = m.lossyScale;
                return;
            }
            // Raiz da visita = espaço do modelo; os atores são filhos diretos.
            t.localPosition = m.GetColumn(3);
            t.localRotation = m.rotation;
            t.localScale = m.lossyScale;
        }

        private void SetWorld(Transform t, Matrix4x4 local)
        {
            var w = transform.localToWorldMatrix * local;
            t.SetPositionAndRotation(w.GetColumn(3), w.rotation);
        }
    }
}
