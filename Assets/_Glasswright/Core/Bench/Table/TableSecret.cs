using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · o segredo do vitral (HTML: bancada E3, x6, m0, us, ps, fs, ms): o motivo escondido
    /// (<see cref="HiddenMotifs"/>) é achado segurando contra a luz a peça que o tem por ,45 s, ou passando a lupa a
    /// até 46 px dele por ,7 s; fora disso o tempo junta volta duas vezes mais rápido. Enquanto não foi achado, ele
    /// cintila ,9 s a cada 7 s; quando a peça dele encaixa pela primeira vez, a mesa dá a dica uma vez no jogo.
    /// </summary>
    public sealed class TableSecret
    {
        /// <summary>Segundos contra a luz para achar (HTML: .45).</summary>
        public const double LightSeconds = .45;

        /// <summary>Segundos de lupa para achar (HTML: .7).</summary>
        public const double LensSeconds = .7;

        /// <summary>Distância do ponteiro ao motivo, em px de tela, que a lupa aceita (HTML: 46).</summary>
        public const double LensReach = 46;

        /// <summary>Raio mínimo do motivo aumentado na lupa, em px de tela (HTML: D.r · 2,5 ≥ 5).</summary>
        public const double LensMinRadius = 5;

        /// <summary>A lupa aumenta 2,5× (HTML: Cs).</summary>
        public const double LensZoom = 2.5;

        /// <summary>Quanto mais rápido o tempo junto volta fora do motivo (HTML: V5 − A · 2).</summary>
        public const double Decay = 2;

        /// <summary>A cintilação: período, duração e alfa fixo com movimento reduzido (HTML: ga % 7 / ,9, R.movReduzido ? ,3).</summary>
        public const double TwinklePeriod = 7, TwinkleLength = .9, ReducedTwinkle = .3;

        /// <summary>O primeiro brilho vem entre 2 e 5 s (HTML: ga = 2 + random · 3).</summary>
        public const double TwinkleStartMin = 2, TwinkleStartRange = 3;

        /// <summary>O tamanho da cintilação em px de tela: raio · 1,7, entre 8 e 24 (HTML: Z).</summary>
        public const double TwinkleMin = 8, TwinkleMax = 24, TwinkleFactor = 1.7;

        /// <summary>A dica só vem com pelo menos 5 peças fora do lugar (HTML: v.pecas.filter(!enc).length &lt; 5).</summary>
        public const int HintMinLoose = 5;

        /// <summary>Quanto o papel sobe acima do ponto, em px de tela (HTML: F.y − 34 na dica, ftxS.y − 36 no achado).</summary>
        public const double HintLift = 34, FoundLift = 36;

        /// <summary>O papel fica o tempo de leitura e mais 1,5 s (HTML: ftx_dur(D) + 1500).</summary>
        public const double NoteExtraSeconds = 1.5;

        /// <summary>Como foi achado (HTML: como).</summary>
        public const string ByLight = "luz", ByLens = "lupa";

        // HTML: Fe, os ids dos motivos (chaves de p.segredos).
        private static readonly Dictionary<HiddenMotifKind, string> MotifIds = new Dictionary<HiddenMotifKind, string>
        {
            [HiddenMotifKind.Cat] = "gato", [HiddenMotifKind.Ball] = "bola", [HiddenMotifKind.Glasses] = "oculos",
            [HiddenMotifKind.Key] = "chave", [HiddenMotifKind.Bell] = "sino", [HiddenMotifKind.Mask] = "mascara",
            [HiddenMotifKind.Ladybird] = "joaninha", [HiddenMotifKind.Paws] = "patas", [HiddenMotifKind.Fish] = "peixe",
            [HiddenMotifKind.Signature] = "assinatura", [HiddenMotifKind.Brush] = "pincel",
            [HiddenMotifKind.Train] = "trem",
        };

        private readonly BenchTable _table;
        private double _twinkleClock;

        /// <summary>
        /// O segredo de <paramref name="glass"/> na mesa <paramref name="table"/>; <paramref name="found"/> quando o
        /// jogo salvo já o tem (HTML: d0). <paramref name="twinkleStart"/> é o relógio inicial da cintilação, entre 2 e
        /// 5 s.
        /// </summary>
        public TableSecret(BenchTable table, StainedGlass glass, bool found, double twinkleStart)
        {
            _table = table;
            Motif = HiddenMotifs.Place(glass);
            Found = found;
            _twinkleClock = twinkleStart;
            // HTML: x6, a primeira peça (o chumbo não conta) cujo polígono contém o ponto do motivo.
            if (Motif != null)
                Piece = table.Pieces.FirstOrDefault(p =>
                    !p.IsLead && BenchTable.ContainsDesignPoint(p.Shape, Motif.Center));
        }

        /// <summary>O motivo e o lugar dele no desenho, ou null se o vitral não tem (HTML: E3).</summary>
        public HiddenMotifPlacement Motif { get; }

        /// <summary>A peça que tem o motivo (HTML: x6).</summary>
        public TablePiece Piece { get; }

        /// <summary>O segredo já foi achado.</summary>
        public bool Found { get; private set; }

        /// <summary>Ainda há segredo a achar nesta mesa (HTML: !d0()).</summary>
        public bool Active => Motif != null && Piece != null && !Found;

        /// <summary>O tempo junto sobre o motivo (HTML: V5).</summary>
        public double Progress { get; private set; }

        /// <summary>O id do HTML do motivo ("gato", "chave"…), ou null.</summary>
        public string MotifId => Motif == null ? null : MotifIds[Motif.Kind];

        /// <summary>O id do HTML de um motivo.</summary>
        public static string IdOf(HiddenMotifKind kind) => MotifIds[kind];

        /// <summary>
        /// O motivo na tela: x, y e o raio, em px lógicos (HTML: m0). Null com a peça num monte, escondida ou de verso.
        /// </summary>
        public double3? Spot(TableCamera camera)
        {
            var a = Piece;
            if (Motif == null || a == null || a.OffTable) return null;
            var d = (Motif.Center - a.Shape.Center) * _table.BoardScale;
            double2 world;
            var scale = 1.0;
            if (a.Placed) world = a.Target + d;
            else
            {
                if (a.Back) return null;
                scale = a.Scale;
                double c = math.cos(a.Angle), s = math.sin(a.Angle);
                var v = d * scale;
                world = a.Position + new double2(v.x * c - v.y * s, v.x * s + v.y * c);
            }
            var screen = camera.WorldToScreen(world);
            return new double3(screen, Motif.Radius * _table.BoardScale * camera.Zoom * scale);
        }

        /// <summary>
        /// Um passo de <paramref name="dt"/> s (HTML: us): conta enquanto a peça contra a luz
        /// (<paramref name="closeUp"/>) é a do motivo, ou enquanto a lupa ligada (<paramref name="lensOn"/>) está com o
        /// <paramref name="pointer"/> a até 46 px dele. Devolve "luz" ou "lupa" no passo em que acha; senão null.
        /// </summary>
        public string Advance(double dt, bool assembling, TablePiece closeUp, bool lensOn, double2? pointer,
            TableCamera camera)
        {
            if (!Active || !assembling)
            {
                Progress = 0;
                return null;
            }
            string how = null;
            if (closeUp != null && closeUp == Piece) how = ByLight;
            else if (lensOn && pointer != null)
            {
                var d = Spot(camera);
                if (d != null && d.Value.z * LensZoom >= LensMinRadius &&
                    math.distance(pointer.Value, d.Value.xy) < LensReach)
                    how = ByLens;
            }
            if (how == null)
            {
                Progress = math.max(0, Progress - dt * Decay);
                return null;
            }
            Progress += dt;
            if (Progress < (how == ByLight ? LightSeconds : LensSeconds)) return null;
            Progress = 0;
            Found = true;
            return how;
        }

        /// <summary>
        /// Guarda o achado em <paramref name="state"/> (HTML: ps, f.s.segredos[t.id]); o corte é o id do HTML.
        /// </summary>
        public void Record(GameState state, string glassId, string cut, string how)
        {
            state.Secrets[glassId] = new SecretRecord { Day = state.Day, Cut = cut, Motif = MotifId, How = how };
        }

        /// <summary>
        /// A cintilação de um passo de <paramref name="dt"/> s (HTML: fs): o alfa (0 quando apagada) e o motivo na
        /// tela em <paramref name="spot"/>. Não corre com a peça contra a luz erguida, fora da montagem nem com o motivo
        /// fora da tela de 1920 × 1080.
        /// </summary>
        public double Twinkle(double dt, bool assembling, bool closeUpRaised, TableCamera camera, bool reducedMotion,
            out double3 spot)
        {
            spot = default;
            if (!Active || !assembling || closeUpRaised) return 0;
            var f = Spot(camera);
            if (f == null) return 0;
            var p = f.Value;
            if (p.x < 0 || p.x > TableLayout.ScreenWidth || p.y < 0 || p.y > TableLayout.ScreenHeight) return 0;
            _twinkleClock += dt;
            spot = p;
            var d = _twinkleClock % TwinklePeriod / TwinkleLength;
            var o = reducedMotion ? ReducedTwinkle : d < 1 ? math.sin(math.PI * d) : 0;
            return o <= .01 ? 0 : o;
        }

        /// <summary>O tamanho da cintilação para um motivo de raio <paramref name="radius"/> na tela (HTML: Z).</summary>
        public static double TwinkleSize(double radius) => math.max(TwinkleMin, math.min(TwinkleMax, radius * TwinkleFactor));

        /// <summary>
        /// A peça <paramref name="snapped"/> acabou de encaixar: a dica do segredo vem agora (HTML: ms)? Só para a peça
        /// do motivo, uma vez no jogo (<paramref name="hintShown"/>), fora da encomenda da Lucy e do tutorial
        /// (<paramref name="skip"/>) e com pelo menos 5 peças fora do lugar.
        /// </summary>
        public bool ShouldHint(TablePiece snapped, bool hintShown, bool skip)
        {
            if (snapped == null || !Active || snapped != Piece || hintShown || skip) return false;
            return _table.Pieces.Count(p => !p.Placed) >= HintMinLoose;
        }

        /// <summary>Quanto o papel fica à vista (HTML: ftx_dur(texto) + 1500).</summary>
        public static double NoteSeconds(string text) => TableNotices.Duration(text) + NoteExtraSeconds;
    }
}
