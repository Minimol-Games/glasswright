using System;
using System.Collections.Generic;

namespace Glasswright.Framework.Reading
{
    /// <summary>
    /// A05 · avanço de leitura (HTML: GWLE, app.js L1074): nenhum texto some por tempo. Diálogo (modal): o 1º clique
    /// completa a digitação, o 2º avança. Legenda (não modal): fica até um clique, que não é engolido. Só é ignorado o
    /// aperto que começou antes de o texto abrir e o 2º clique de um duplo-clique que completou a digitação (&lt; 220 ms).
    /// O tempo vem de quem chama (segundos reais), para ser testável e independente de frame rate. Pausa, telas que
    /// não contam (opções, pausa) e o balão escondido ficam com a apresentação, que então não chama.
    /// </summary>
    public sealed class ReadingAdvance
    {
        /// <summary>Entrada sem dispositivo conhecido é ignorada nos primeiros 350 ms (MIN).</summary>
        public const double MinSeconds = 0.35;

        /// <summary>Janela do duplo-clique que completou a digitação (LIDO).</summary>
        public const double DoubleClickSeconds = 0.22;

        /// <summary>A dica aparece 1,5 s depois de o texto abrir (DICA)…</summary>
        public const double HintSeconds = 1.5;

        /// <summary>…e 400 ms depois de terminada a leitura.</summary>
        public const double HintAfterReadSeconds = 0.4;

        /// <summary>Legenda na fila abre 120 ms depois de o texto anterior fechar.</summary>
        public const double QueueDelaySeconds = 0.12;

        private readonly Queue<Action> _queue = new Queue<Action>();
        private double _openedAt;
        private double? _readAt;
        private double? _completedAt;
        private double _lastPointerDown = double.NegativeInfinity;
        private double _lastKeyDown = double.NegativeInfinity;
        private double? _queueAt;
        private InputVia _via = InputVia.Mouse;
        private InputVia _device = InputVia.Mouse;

        /// <summary>O texto aberto, ou null.</summary>
        public ReadingText Active { get; private set; }

        /// <summary>O último dispositivo usado (para os glifos: Enter no teclado e no mouse, A no gamepad).</summary>
        public InputVia LastVia => _device;

        /// <summary>
        /// O jogador usou outro dispositivo, em qualquer tecla ou botão: só os glifos mudam (HTML: GWGLIF.set); a dica do
        /// texto espera a tecla ou o clique dele (GWLE).
        /// </summary>
        public void Use(InputVia via) => _device = via;

        /// <summary>A dica "… para continuar" está à vista.</summary>
        public bool HintVisible { get; private set; }

        /// <summary>Qual dica mostrar, pelo texto e pelo último dispositivo (GWLE.texto).</summary>
        public ReadingHint Hint
        {
            get
            {
                if (Active != null && Active.Last) return ReadingHint.Close;
                if (Active != null && Active.Kind == ReadingKind.Caption) return ReadingHint.Caption;
                return _via switch
                {
                    InputVia.Keyboard => ReadingHint.Enter,
                    InputVia.Gamepad => ReadingHint.ButtonA,
                    InputVia.Touch => ReadingHint.Tap,
                    _ => ReadingHint.Click,
                };
            }
        }

        /// <summary>O último aperto do ponteiro caiu num texto modal: a apresentação o engole (não chega à cena).</summary>
        public bool PointerDownSwallowed { get; private set; }

        /// <summary>Abre um texto; o que estava aberto é trocado sem avançar (GWLE.abre).</summary>
        public void Open(ReadingText text, double now)
        {
            if (Active != null) CloseInternal(now, swap: true);
            Active = text ?? throw new ArgumentNullException(nameof(text));
            _openedAt = now;
            _readAt = text.Typewriter != null && !text.Typewriter.Done ? (double?)null : now;
            _completedAt = null;
            HintVisible = false;
        }

        /// <summary>Fecha o texto pelo código, sem avançar. Devolve false se não havia texto.</summary>
        public bool Close(double now) => CloseInternal(now, swap: false) != null;

        /// <summary>Texto que chegou durante outro: abre na vez dele (GWLE.fila).</summary>
        public void Enqueue(Action open)
        {
            _queue.Enqueue(open ?? throw new ArgumentNullException(nameof(open)));
            if (Active == null && _queueAt == null) _queueAt = double.NegativeInfinity;
        }

        /// <summary>Aperto do mouse ou toque, antes de a cena ver o evento.</summary>
        public void PointerDown(InputVia via, double now)
        {
            _via = _device = via;
            _lastPointerDown = now;
            PointerDownSwallowed = Active != null && Active.Modal;
        }

        /// <summary>
        /// Clique (mouse/toque). Devolve true se o clique é do texto e não deve seguir para a cena: modal sempre;
        /// legenda nunca (ela fecha e a ação do jogador continua).
        /// </summary>
        public bool Click(double now)
        {
            if (Active == null) return false;
            if (Active.Modal)
            {
                Touch(now, _lastPointerDown);
                return true;
            }
            if (_lastPointerDown >= _openedAt) AdvanceAndClose(now);
            return false;
        }

        /// <summary>
        /// Enter/Espaço/A (teclado ou controle). Devolve true se a tecla é do texto (modal). Tecla repetida (segurada)
        /// nunca avança.
        /// </summary>
        public bool Key(InputVia via, double now, bool repeat)
        {
            _via = _device = via;
            if (!repeat) _lastKeyDown = now;
            if (Active == null) return false;
            if (Active.Modal)
            {
                if (!repeat) Touch(now, _lastKeyDown);
                return true;
            }
            if (!repeat && _lastKeyDown >= _openedAt) AdvanceAndClose(now);
            return false;
        }

        /// <summary>Avanço por outra via (ex.: o toque que começa a massa): ignorado nos primeiros 350 ms.</summary>
        public bool Advance(double now) => Touch(now, null);

        /// <summary>Relógio (o HTML usa 120 ms): marca a leitura terminada, mostra a dica e abre a fila.</summary>
        public void Tick(double now)
        {
            var a = Active;
            if (a == null)
            {
                if (_queueAt != null && now >= _queueAt && _queue.Count > 0)
                {
                    _queueAt = null;
                    _queue.Dequeue()();
                }
                return;
            }
            if (a.Typewriter != null && a.Typewriter.Done && _readAt == null) _readAt = now;
            if (!HintVisible && _readAt != null && now - _openedAt >= HintSeconds && now - _readAt >= HintAfterReadSeconds)
                HintVisible = true;
        }

        // GWLE.toque: pressedAt é o aperto deste gesto pela via (mouse/tecla), ou null para outra via.
        private bool Touch(double now, double? pressedAt)
        {
            var a = Active;
            if (a == null) return false;
            if (pressedAt.HasValue ? pressedAt.Value < _openedAt : now - _openedAt < MinSeconds) return true;
            if (a.Typewriter != null && !a.Typewriter.Done)
            {
                a.Typewriter.Finish();
                _readAt = now;
                _completedAt = now;
                return true;
            }
            _readAt ??= now;
            // Só o duplo-clique que completou a digitação é segurado; leitura terminada sozinha avança no 1º clique.
            if (_completedAt != null && now - _completedAt < DoubleClickSeconds) return true;
            AdvanceAndClose(now);
            return true;
        }

        private void AdvanceAndClose(double now)
        {
            var a = CloseInternal(now, swap: false);
            a?.OnAdvance?.Invoke();
        }

        private ReadingText CloseInternal(double now, bool swap)
        {
            var a = Active;
            if (a == null) return null;
            Active = null;
            HintVisible = false;
            if (!swap && _queue.Count > 0) _queueAt = now + QueueDelaySeconds;
            return a;
        }
    }
}
