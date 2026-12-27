using System;
using System.Collections.Generic;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · a fila dos avisos do canto (HTML: d2, pe, V0 e m8): um aviso igual a um que ainda espera não entra; ficam à
    /// vista no máximo 2; cada um dura 2,4 s + 60 ms por palavra (ftx_dur) e leva ,3 s saindo antes de dar a vez.
    /// </summary>
    public sealed class TableNotices
    {
        /// <summary>Quantos avisos ficam à vista de uma vez (HTML: m8 &gt;= 2).</summary>
        public const int MaxShown = 2;

        /// <summary>Quanto o aviso leva saindo (HTML: setTimeout(…, 300) depois de .sai).</summary>
        public const double ExitSeconds = .3;

        private readonly List<TableNotice> _waiting = new List<TableNotice>();
        private readonly List<TableNotice> _shown = new List<TableNotice>();

        /// <summary>Os avisos à vista, do mais antigo ao mais novo (o mais novo embaixo, HTML: append na coluna).</summary>
        public IReadOnlyList<TableNotice> Shown => _shown;

        /// <summary>Quanto o aviso fica à vista: 2,4 s + 60 ms por palavra (HTML: ftx_dur).</summary>
        public static double Duration(string text)
        {
            var words = 0;
            var inWord = false;
            foreach (var c in text ?? "")
            {
                var space = char.IsWhiteSpace(c);
                if (!space && !inWord) words++;
                inWord = !space;
            }
            return (2400 + 60 * words) / 1000.0;
        }

        /// <summary>Pede um aviso (HTML: d2). Devolve se a lista à vista mudou.</summary>
        public bool Push(string text, string icon = "info")
        {
            foreach (var w in _waiting)
                if (w.Text == text)
                    return false;
            _waiting.Add(new TableNotice(text, icon, Duration(text)));
            return Pump();
        }

        /// <summary>
        /// Mostra na hora um aviso com botão, por <paramref name="seconds"/> segundos (HTML: B0). Ele não espera na fila
        /// nem ocupa uma das vagas dela.
        /// </summary>
        public void ShowAction(string text, string icon, string actionText, double seconds, Action action) =>
            _shown.Add(new TableNotice(text, icon, seconds, actionText, action));

        /// <summary>Anda <paramref name="dt"/> segundos. Devolve se a lista à vista mudou.</summary>
        public bool Advance(double dt)
        {
            var changed = false;
            for (var i = _shown.Count - 1; i >= 0; i--)
            {
                var n = _shown[i];
                var was = n.Leaving;
                n.Age += dt;
                if (n.Leaving != was) changed = true;
                if (n.Age < n.Duration + ExitSeconds) continue;
                _shown.RemoveAt(i);
                changed = true;
            }
            return Pump() | changed;
        }

        /// <summary>Tira todos (outra mesa).</summary>
        public void Clear()
        {
            _waiting.Clear();
            _shown.Clear();
        }

        // HTML: pe, mostra o primeiro da fila enquanto houver vaga.
        private bool Pump()
        {
            var changed = false;
            var taken = 0;
            foreach (var n in _shown)
                if (n.ActionText == null)
                    taken++;
            for (; taken < MaxShown && _waiting.Count > 0; taken++)
            {
                _shown.Add(_waiting[0]);
                _waiting.RemoveAt(0);
                changed = true;
            }
            return changed;
        }
    }
}
