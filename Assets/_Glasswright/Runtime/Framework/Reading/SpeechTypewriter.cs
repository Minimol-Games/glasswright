using System;
using Glasswright.Core.Characters;

namespace Glasswright.Framework.Reading
{
    /// <summary>
    /// F03 · a digitação de uma fala: letras por segundo em tempo real, e o 1º clique mostra o resto (HTML:
    /// GWJUICE.digita). Quem apresenta chama <see cref="Tick"/> e mostra <see cref="VisibleText"/>.
    /// </summary>
    public sealed class SpeechTypewriter : ITypewriter
    {
        private readonly double _start;
        private readonly double _speed;
        private string _text;
        private int _length;
        private int _shown;

        public SpeechTypewriter(string text, double charactersPerSecond, double now)
        {
            if (charactersPerSecond <= 0) throw new ArgumentOutOfRangeException(nameof(charactersPerSecond));
            _start = now;
            _speed = charactersPerSecond;
            SetText(text);
        }

        public bool Done { get; private set; }

        /// <summary>A fala com as letras que já apareceram; o resto está lá, transparente.</summary>
        public string VisibleText { get; private set; }

        /// <summary>Troca o texto (a língua mudou), sem voltar ao começo.</summary>
        public void SetText(string text)
        {
            _text = text ?? "";
            _length = SpeechReveal.Length(_text);
            Refresh();
        }

        public void Tick(double now)
        {
            if (Done) return;
            var shown = (int)Math.Min(_length, Math.Max(0, Math.Floor((now - _start) * _speed)));
            if (shown == _shown && shown < _length) return;
            _shown = shown;
            Done = shown >= _length;
            Refresh();
        }

        public void Finish()
        {
            Done = true;
            Refresh();
        }

        private void Refresh() => VisibleText = Done ? _text : SpeechReveal.Show(_text, _shown);
    }
}
