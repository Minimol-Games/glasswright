using System;
using System.Collections.Generic;
using Glasswright.Core.Characters;
using Glasswright.Framework.Reading;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.Characters
{
    /// <summary>
    /// F01–F03 · o personagem no cenário: uma figura de papel de corpo inteiro com o pé no chão do cômodo, que respira e
    /// pisca, e o balão preso à cabeça dela, onde a fala se digita. Só mostra: quem abre e fecha a fala é o
    /// <see cref="ReadingAdvance"/>. HTML: GWFIG e Oe.say.
    /// </summary>
    public sealed class CharacterStageView : MonoBehaviour
    {
        private const string HiddenClass = "gw-oculto";
        private const string HintSymbol = " ▾";

        // HTML: animation gwRetRespF e gwRetResp2; 0,7% de altura no corpo e 1,5 de 1000 na cabeça.
        private const float BreathStretch = 0.007f;
        private const float BreathLift = 0.15f;

        // HTML: svg.gwRet.davyUp #davy, translateY(-20px) de 1000.
        private const float FrontLift = 2f;

        private static readonly string[] HourClasses = { "gw-figure--manha", "gw-figure--tarde", "gw-figure--noite" };
        private static readonly string[] SideClasses = { "gw-balloon--above", "gw-balloon--right", "gw-balloon--left" };

        [SerializeField] private UIDocument _document;

        [Tooltip("A câmera da casa, que projeta o pé da figura na tela")]
        [SerializeField] private Camera _camera;

        [SerializeField] private CharacterArt[] _characters = new CharacterArt[0];

        [Tooltip("Sem respirar e sem digitar letra por letra (A10)")]
        [SerializeField] private bool _reducedMotion;

        private readonly List<VisualElement> _bodies = new List<VisualElement>();
        private readonly List<VisualElement> _heads = new List<VisualElement>();
        private readonly List<VisualElement> _fronts = new List<VisualElement>();
        private BlinkClock _blink;
        private ReadingAdvance _reading;
        private Func<string> _hintText;
        private VisualElement _figure;
        private VisualElement _light;
        private VisualElement _balloon;
        private VisualElement _tail;
        private Label _name;
        private Label _text;
        private Label _hint;
        private CharacterArt _art;
        private Transform _foot;
        private VectorImage _shownHead;
        private double _enteredAt;
        private LocalizedString _speech;
        private LocalizedString _shownName;
        private SpeechTypewriter _typewriter;
        private float _height;

        /// <summary>Quem está em cena, ou null.</summary>
        public CharacterId? Current => _art?.Id;

        public CharacterExpression Expression { get; private set; }

        public bool ReducedMotion
        {
            get => _reducedMotion;
            set => _reducedMotion = value;
        }

        /// <summary>O balão está à vista (para os testes).</summary>
        internal bool BalloonShown => _balloon != null && !_balloon.ClassListContains(HiddenClass);

        internal string BalloonText => _text?.text;

        internal string BalloonName => _name?.text;

        internal Rect FigureRect => _figure.worldBound;

        internal Rect BalloonRect => _balloon.worldBound;

        internal VectorImage ShownHead => _shownHead;

        /// <summary>A luz do vitral no chão, ou null (para os testes).</summary>
        internal Color? FloorLight { get; private set; }

        /// <summary>O Davy está na ponta dos pés: é ele quem fala (para os testes).</summary>
        internal bool FrontRaised { get; private set; }

        /// <param name="hintText">A dica do último dispositivo usado, a mesma da legenda.</param>
        public void Init(ReadingAdvance reading, Func<string> hintText)
        {
            _reading = reading ?? throw new ArgumentNullException(nameof(reading));
            _hintText = hintText ?? throw new ArgumentNullException(nameof(hintText));
        }

        private void OnEnable()
        {
            _blink ??= new BlinkClock(() => UnityEngine.Random.value);
            var root = _document.rootVisualElement;
            _figure = root.Q("figure");
            _light = root.Q("figure-light");
            _balloon = root.Q("balloon");
            _tail = root.Q("balloon-tail");
            _name = root.Q<Label>("balloon-name");
            _text = root.Q<Label>("balloon-text");
            _hint = root.Q<Label>("balloon-hint");
            root.Query(className: "gw-figure__body").ToList(_bodies);
            root.Query(className: "gw-figure__head").ToList(_heads);
            root.Query(className: "gw-figure__front").ToList(_fronts);
            Hide();
        }

        private void OnDisable()
        {
            Listen(ref _speech, null, OnSpeech);
            Listen(ref _shownName, null, OnName);
        }

        /// <summary>
        /// Põe um personagem em cena, com o pé em <paramref name="foot"/>; o mesmo que já está só troca de rosto. Entra
        /// por corte (HTML: Oe.portrait → GWFIG.mostra).
        /// </summary>
        /// <param name="height">A altura em metros naquele lugar, se não for a do personagem (HTML: fn.h).</param>
        public void Show(CharacterId id, CharacterExpression expression, Transform foot, float? height = null)
        {
            var art = Array.Find(_characters, c => c.Id == id) ?? throw new ArgumentException("Personagem sem desenho: " + id);
            Expression = expression;
            if (_art != art)
            {
                Hide();
                _art = art;
                _enteredAt = Time.realtimeSinceStartupAsDouble;
                _blink.Start(_enteredAt);
                Paint(_bodies, art.Body);
                Paint(_fronts, art.Front);
                Listen(ref _shownName, art.Name, OnName);
            }
            _foot = foot;
            _height = height ?? art.Height;
            Refresh();
        }

        public void SetExpression(CharacterExpression expression)
        {
            Expression = expression;
            if (_art != null) Refresh();
        }

        /// <summary>O tom da figura acompanha a hora do cômodo (HTML: #gwFigs[data-hora]).</summary>
        public void SetHour(int hour)
        {
            for (var i = 0; i < HourClasses.Length; i++) _figure.EnableInClassList(HourClasses[i], i == hour);
        }

        /// <summary>
        /// A mancha de luz do vitral aos pés de quem está em cena, até ele sair; null apaga (HTML: GWRET.tinge, --tg).
        /// </summary>
        public void SetFloorLight(Color? light)
        {
            FloorLight = light;
            if (_light == null) return;
            _light.EnableInClassList(HiddenClass, light == null);
            if (light is not { } c || c.maxColorComponent <= 0) return;
            // No HTML a mancha só clareia o chão (mix-blend-mode: screen). Aqui o brilho da cor vai para a transparência, que
            // dá o mesmo no canal mais forte e quase o mesmo nos outros.
            var bright = c.maxColorComponent;
            _light.style.unityBackgroundImageTintColor = new Color(c.r / bright, c.g / bright, c.b / bright, (float)WindowLight.Strength * bright);
        }

        /// <summary>
        /// Prepara o balão para uma fala e devolve a digitação dela, para o texto aberto no avanço de leitura. O balão
        /// aparece quando esse texto abre (HTML: Oe.say → GWFIG.balao e GWJUICE.digita).
        /// </summary>
        public ITypewriter Speak(LocalizedString body)
        {
            if (_art == null) throw new InvalidOperationException("Ninguém em cena para falar.");
            _typewriter = new SpeechTypewriter("", ClientCues.TypingSpeed(_art.Id), Time.realtimeSinceStartupAsDouble);
            Listen(ref _speech, body, OnSpeech);
            if (_reducedMotion) _typewriter.Finish();
            return _typewriter;
        }

        /// <summary>Tira a figura e o balão de cena (HTML: Oe.portrait(null)).</summary>
        public void Hide()
        {
            _art = null;
            _foot = null;
            _shownHead = null;
            _typewriter = null;
            FrontRaised = false;
            SetFloorLight(null);
            Listen(ref _speech, null, OnSpeech);
            _figure?.AddToClassList(HiddenClass);
            _balloon?.AddToClassList(HiddenClass);
        }

        // Depois das câmeras.
        private void LateUpdate()
        {
            if (_art != null) Refresh();
        }

        private void Refresh()
        {
            var now = Time.realtimeSinceStartupAsDouble;
            var panel = _figure.panel;
            var visible = panel != null && _foot != null && _camera != null && _camera.isActiveAndEnabled &&
                          _camera.WorldToViewportPoint(_foot.position).z > 0;
            _figure.EnableInClassList(HiddenClass, !visible);
            var active = _reading?.Active;
            var speaking = visible && _typewriter != null && active != null && active.Typewriter == _typewriter;
            _balloon.EnableInClassList(HiddenClass, !speaking);
            if (!visible) return;

            Animate(now);
            var placement = new FigurePlacement(OnPanel(panel, _foot.position), OnPanel(panel, _foot.position + Vector3.up * _height));
            _figure.style.width = (float)placement.Size.x;
            _figure.style.height = (float)placement.Size.y;
            _figure.style.translate = At(placement.Position);
            if (speaking) RefreshBalloon(placement, now);
        }

        private void Animate(double now)
        {
            var head = _art.Head(Expression, _blink.IsClosed(now));
            if (head != _shownHead)
            {
                _shownHead = head;
                Paint(_heads, head);
            }
            var breath = _reducedMotion ? 0 : (float)BreathCycle.At(now - _enteredAt);
            var stretch = new Scale(new Vector3(1, 1 + BreathStretch * breath, 1));
            foreach (var b in _bodies) b.style.scale = stretch;
            var lift = new Translate(0, Length.Percent(-BreathLift * breath));
            foreach (var h in _heads) h.style.translate = lift;
        }

        private void RefreshBalloon(FigurePlacement placement, double now)
        {
            _typewriter.Tick(now);
            if (_text.text != _typewriter.VisibleText) _text.text = _typewriter.VisibleText;
            _hint.text = (_hintText() ?? "") + HintSymbol;
            _hint.style.visibility = _reading.HintVisible ? Visibility.Visible : Visibility.Hidden;
            var size = new double2(_balloon.layout.width, _balloon.layout.height);
            // O primeiro quadro ainda não tem o tamanho do balão.
            var ready = !double.IsNaN(size.x) && size.x > 0;
            _balloon.style.opacity = ready ? 1 : 0;
            if (!ready) return;
            var screen = _balloon.parent.layout.size;
            var at = placement.Balloon(size, new double2(screen.x, screen.y), out var side, out var tail);
            _balloon.style.translate = At(at);
            for (var i = 0; i < SideClasses.Length; i++) _balloon.EnableInClassList(SideClasses[i], i == (int)side);
            var above = side == BalloonSide.Above;
            _tail.style.left = above ? (float)tail : StyleKeyword.Null;
            _tail.style.top = above ? StyleKeyword.Null : (float)tail;
        }

        private double2 OnPanel(IPanel panel, Vector3 world)
        {
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(panel, world, _camera);
            return new double2(p.x, p.y);
        }

        private void OnSpeech(string value)
        {
            _typewriter?.SetText(value);
            // HTML: /^\s*Davy:/, o menino fica na ponta dos pés quando é ele quem fala.
            FrontRaised = value.TrimStart().StartsWith("Davy:", StringComparison.Ordinal);
            foreach (var f in _fronts) f.style.translate = new Translate(0, Length.Percent(FrontRaised ? -FrontLift : 0));
        }

        private void OnName(string value) => _name.text = value.ToUpper(System.Globalization.CultureInfo.InvariantCulture);

        private static void Listen(ref LocalizedString current, LocalizedString next, LocalizedString.ChangeHandler handler)
        {
            if (current != null) current.StringChanged -= handler;
            current = next;
            if (next != null && !next.IsEmpty) next.StringChanged += handler;
        }

        private static void Paint(List<VisualElement> layers, VectorImage art)
        {
            foreach (var e in layers)
                e.style.backgroundImage = art != null ? new StyleBackground(art) : new StyleBackground(StyleKeyword.None);
        }

        private static Translate At(double2 p) => new Translate((float)p.x, (float)p.y);
    }
}
