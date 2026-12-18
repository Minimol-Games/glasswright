using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D03 · o pano na mesa: esfrega as peças sujas pelo caminho do cursor, deixa limpa a peça que passa de 95%, seca
    /// as máscaras e faz a limpeza rápida. HTML: l0, C7.localUV, c0, ia, o núcleo do E5 e as partes do laço da
    /// interface da bancada que cuidam da sujeira (a varrida do q7/_2, o traço K e o atualizar de cada suja).
    /// </summary>
    public sealed class TableCloth
    {
        /// <summary>Raio do pano, em px da mesa (HTML: c0).</summary>
        public const double DefaultRadius = 26;

        /// <summary>Raio do pano com a ferramenta Pano macio (HTML: c0, f.panoMacio()).</summary>
        public const double SoftClothRadius = 40;

        /// <summary>A peça que passa desta fração limpa fica limpa de vez (HTML: ia, fracaoLimpa() &gt;= ,95).</summary>
        public const double CleanThreshold = .95;

        /// <summary>Passo máximo do pano entre dois pontos, em px da mesa (HTML: l0, ceil(distância / 8)).</summary>
        public const double StepLength = 8;

        /// <summary>De quanto em quanto tempo o traço confere as peças tocadas (HTML: K.t &gt; ,1).</summary>
        public const double StrokeCheckInterval = .1;

        /// <summary>Duração do gesto de limpar por clique (HTML: limpandoClique / ,4).</summary>
        public const double ClickCleanDuration = .4;

        /// <summary>Duração da limpeza rápida (HTML: _2, o2(t / ,8)).</summary>
        public const double QuickCleanDuration = .8;

        /// <summary>Quanto o brilho da peça limpa apaga por segundo (HTML: limpaBrilho − A · 1,6).</summary>
        public const double CleanGlowFade = 1.6;

        /// <summary>D03 · quanto dura o sumir da sujeira da janela fechada ainda suja, em segundos (HTML: sujaFade, ,8).</summary>
        public const double DirtFadeDuration = .8;

        private readonly List<TablePiece> _stroke = new List<TablePiece>();
        private readonly HashSet<TablePiece> _strokeSet = new HashSet<TablePiece>();
        private double2 _strokeFrom;
        private double _strokeTime;
        private List<TablePiece> _quick;
        private double _quickTime;

        public TableCloth(BenchTable table)
        {
            Table = table;
        }

        /// <summary>A mesa onde o pano age.</summary>
        public BenchTable Table { get; }

        /// <summary>Raio do pano, em px da mesa: 26, ou 40 com o Pano macio (HTML: c0).</summary>
        public double Radius { get; set; } = DefaultRadius;

        /// <summary>Um traço do pano em andamento (HTML: K, sem rapida).</summary>
        public bool Stroking { get; private set; }

        /// <summary>A limpeza rápida em andamento (HTML: _2).</summary>
        public bool QuickCleaning => _quick != null;

        /// <summary>Uma peça ficou limpa de vez (HTML: E5).</summary>
        public event Action<TablePiece> PieceCleaned;

        /// <summary>D10 · uma passada tirou sujeira de alguma peça: o pano foi usado (HTML: l2.size &amp;&amp; ftxA_usou("pano")).</summary>
        public event Action Rubbed;

        /// <summary>
        /// Onde o ponto <paramref name="world"/> (px da mesa) cai na caixa da peça, em frações da caixa (u, v), com a
        /// peça girada, virada e na escala em que está; a encaixada fica no alvo, sem giro nem verso. HTML: C7.localUV.
        /// </summary>
        public double2 LocalUv(TablePiece piece, double2 world)
        {
            var r = Table.BoardScale * piece.ShownScale;
            var at = piece.Placed ? piece.Target : piece.Position;
            double n = (world.x - at.x) / r, c = (world.y - at.y) / r;
            var l = -(piece.Placed ? 0 : piece.Rotation) * math.PI_DBL / 2;
            double d = math.cos(l), m = math.sin(l);
            double h = n * d - c * m, g = n * m + c * d;
            if (piece.Back && !piece.Placed) h = -h;
            var bb = piece.Dirt?.Box ?? default;
            var center = piece.Shape.Center;
            return new double2((center.x + h - bb.x) / bb.z, (center.y + g - bb.y) / bb.w);
        }

        /// <summary>
        /// Passa o pano de <paramref name="from"/> até <paramref name="at"/> (px da mesa), em passos de até 8 px; sem
        /// <paramref name="from"/>, só no ponto. Cada peça suja ao alcance é esfregada no uv dela, com o raio do pano e
        /// o movimento desde <paramref name="from"/>. Devolve as peças que perderam sujeira, na ordem em que foram
        /// tocadas pela primeira vez. HTML: l0.
        /// </summary>
        public IReadOnlyList<TablePiece> Rub(double2 at, double2? from)
        {
            var touched = new List<TablePiece>();
            var seen = new HashSet<TablePiece>();
            var dist = from.HasValue ? Polygons.Hypot(at.x - from.Value.x, at.y - from.Value.y) : 0;
            var steps = (int)math.max(1, math.ceil(dist / StepLength));
            var s = Table.BoardScale;
            for (var k = 1; k <= steps; k++)
            {
                var t = (double)k / steps;
                var px = from.HasValue ? from.Value.x + (at.x - from.Value.x) * t : at.x;
                var py = from.HasValue ? from.Value.y + (at.y - from.Value.y) * t : at.y;
                foreach (var p in Table.Pieces)
                {
                    var dirt = p.Dirt;
                    if (dirt == null || dirt.Clean || p.Hidden) continue;
                    var bb = dirt.Box;
                    var reach = math.max(bb.z, bb.w) * s * .7 + Radius;
                    var pos = p.Placed ? p.Target : p.Position;
                    if (math.abs(px - pos.x) > reach || math.abs(py - pos.y) > reach) continue;
                    var uv = LocalUv(p, new double2(px, py));
                    if (uv.x < -.3 || uv.x > 1.3 || uv.y < -.3 || uv.y > 1.3) continue;
                    double dx = 0, dy = 0;
                    if (from.HasValue)
                    {
                        // HTML: o movimento é desde o ponto de partida do l0, não desde o passo anterior.
                        var prev = LocalUv(p, from.Value);
                        dx = (uv.x - prev.x) * bb.z;
                        dy = (uv.y - prev.y) * bb.w;
                    }
                    var radius = Radius / s;
                    if (dirt.Rub(uv.x, uv.y, radius / bb.z, radius / bb.w, dx, dy) && seen.Add(p)) touched.Add(p);
                }
            }
            if (touched.Count > 0) Rubbed?.Invoke();
            return touched;
        }

        /// <summary>
        /// Deixa limpas de vez as peças de <paramref name="touched"/> que já passaram de 95% e devolve essas peças
        /// (HTML: ia).
        /// </summary>
        public IReadOnlyList<TablePiece> CleanFinished(IEnumerable<TablePiece> touched)
        {
            var cleaned = new List<TablePiece>();
            foreach (var p in touched.ToList())
            {
                if (p.Dirt == null || p.Dirt.Clean || p.Dirt.CleanFraction() < CleanThreshold) continue;
                Clean(p);
                cleaned.Add(p);
            }
            return cleaned;
        }

        /// <summary>
        /// Deixa a peça limpa de vez e acesa (HTML: E5, limparTudo e limpaBrilho = 1; as faíscas, o som e a volta da
        /// bandeja de limpeza são da apresentação).
        /// </summary>
        public void Clean(TablePiece piece)
        {
            if (piece.Dirt == null) return;
            piece.Dirt.CleanAll();
            piece.CleanGlow = 1;
            piece.BreathTime = 0; // HTML: E5, respira = {t: 0}
            PieceCleaned?.Invoke(piece);
        }

        /// <summary>
        /// Começa o gesto de limpar por clique na peça: ela se limpa sozinha em ,4 s (HTML: limpandoClique = 0, com
        /// acesso.gestos_clique).
        /// </summary>
        public void StartClickClean(TablePiece piece)
        {
            if (piece?.Dirt == null || piece.Dirt.Clean) return;
            piece.ClickCleaning = 0;
        }

        /// <summary>Começa um traço do pano no ponto <paramref name="at"/> (HTML: K = {…}, l0(D, null)).</summary>
        public void BeginStroke(double2 at)
        {
            _stroke.Clear();
            _strokeSet.Clear();
            Stroking = true;
            _strokeTime = 0;
            Add(Rub(at, null));
            _strokeFrom = at;
        }

        /// <summary>Leva o traço até <paramref name="at"/> (HTML: l0(D, K.de), K.de = D).</summary>
        public void MoveStroke(double2 at)
        {
            if (!Stroking) return;
            Add(Rub(at, _strokeFrom));
            _strokeFrom = at;
        }

        /// <summary>Termina o traço e limpa de vez as tocadas que passaram de 95% (HTML: ao soltar, ia(K.tocadas)).</summary>
        public void EndStroke()
        {
            if (!Stroking) return;
            Stroking = false;
            CleanFinished(_stroke);
            _stroke.Clear();
            _strokeSet.Clear();
        }

        /// <summary>
        /// Começa a limpeza rápida de todas as peças sujas: varre em ,8 s e deixa todas limpas. Devolve false se não
        /// houver peça suja. HTML: q7.
        /// </summary>
        public bool StartQuickClean()
        {
            var dirty = Table.Pieces.Where(p => p.Dirt != null && !p.Dirt.Clean && !p.Hidden).ToList();
            if (dirty.Count == 0) return false;
            _quick = dirty;
            _quickTime = 0;
            return true;
        }

        /// <summary>
        /// Avança <paramref name="dt"/> segundos, na ordem do laço da bancada: seca cada máscara e apaga o brilho das
        /// limpas, avança o gesto por clique e o sumir da sujeira da janela fechada, a limpeza rápida e, no traço,
        /// confere as tocadas a cada ,1 s (HTML: suja.atualizar, limpaBrilho, limpandoClique, sujaFade, _2 e K.t).
        /// </summary>
        public void Update(double dt)
        {
            foreach (var p in Table.Pieces)
            {
                p.Dirt?.Update(dt);
                if (p.CleanGlow > 0) p.CleanGlow = math.max(0, p.CleanGlow - dt * CleanGlowFade);
                if (p.ClickCleaning is double click)
                {
                    click += dt;
                    p.ClickCleaning = click;
                    p.Dirt?.Sweep(click / ClickCleanDuration);
                    if (click >= ClickCleanDuration)
                    {
                        p.ClickCleaning = null;
                        Clean(p);
                    }
                }
                // HTML: sujaFade -= dt / ,8; a zero, sai e limparTudo (sem o E5: nem brilho nem vaga).
                if (p.DirtFade is double fade)
                {
                    fade -= dt / DirtFadeDuration;
                    if (fade <= 0)
                    {
                        p.DirtFade = null;
                        p.Dirt?.CleanAll();
                    }
                    else p.DirtFade = fade;
                }
            }
            if (_quick != null)
            {
                _quickTime += dt;
                var f = math.clamp(_quickTime / QuickCleanDuration, 0, 1);
                foreach (var p in _quick) p.Dirt?.Sweep(f);
                if (f >= 1)
                {
                    var done = _quick;
                    _quick = null;
                    foreach (var p in done) Clean(p);
                }
            }
            if (Stroking)
            {
                _strokeTime += dt;
                if (_strokeTime > StrokeCheckInterval)
                {
                    _strokeTime = 0;
                    CleanFinished(_stroke);
                }
            }
        }

        private void Add(IEnumerable<TablePiece> touched)
        {
            foreach (var p in touched)
                if (_strokeSet.Add(p)) _stroke.Add(p);
        }
    }
}
