using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D06 · escolhe as juntas que o ferro fecha na solda. HTML: bancada GWSoldaInstall, _gwInit (com o v0).
    /// </summary>
    public static class SolderJoints
    {
        // HTML: _gwInit, a primeira chave é a mais perto de (J.x + J.w·,2, J.y + J.h·,62).
        private static readonly double2 StartAt = new double2(.2, .62);

        // HTML: _gwInit, para de escolher quando a mais longe fica a menos de 40 px e já há 5.
        private const double MinSpread = 40;
        private const int MinKeys = 5, MaxKeys = 20;

        /// <summary>
        /// Quantas chaves: 5 na solda curta, senão round(peças · ,65) entre 5 e 20 (HTML: _gwInit, N).
        /// </summary>
        public static int KeyCount(int pieceCount, bool shortSolder) =>
            shortSolder ? MinKeys : math.clamp((int)math.floor(pieceCount * .65 + .5), MinKeys, MaxKeys);

        /// <summary>
        /// As juntas da solda do vitral numa mesa com <paramref name="pieceCount"/> peças. As chaves vêm das juntas
        /// com 3 ou mais regiões, e também das de 2 (na borda) quando aquelas não bastam: a primeira é a mais perto
        /// de (,2; ,62) do tabuleiro, e cada uma das outras é a mais longe das já escolhidas. O resto fica em ordem de
        /// distância ao centro do tabuleiro (HTML: _gwInit).
        /// </summary>
        /// <param name="shortSolder">A solda curta, depois da primeira (HTML: curto, flags.primeiraSolda).</param>
        public static SolderPlan Plan(StainedGlass glass, int pieceCount, bool shortSolder)
        {
            var fit = TableBoardFit.For(glass);
            var vertices = new List<SolderJoint>();
            var edges = new List<SolderJoint>();
            foreach (var n in LeadJoints.Build(glass))
            {
                if (!n.IsJoint) continue;
                var j = new SolderJoint(fit.ToTable(n.Position), n.Regions.Count);
                (n.Regions.Count >= 3 ? vertices : edges).Add(j);
            }

            var count = KeyCount(pieceCount, shortSolder);
            var pool = vertices.Count >= count ? vertices : vertices.Concat(edges).ToList();
            var board = TableLayout.Board;
            var keys = new List<SolderJoint>();
            if (pool.Count > 0)
            {
                var start = board.xy + board.zw * StartAt;
                SolderJoint first = null;
                var best = 1e9;
                foreach (var p in pool)
                {
                    var d = Distance(p.Position, start);
                    if (d < best)
                    {
                        best = d;
                        first = p;
                    }
                }
                keys.Add(first);
                while (keys.Count < count)
                {
                    SolderJoint far = null;
                    var farthest = -1.0;
                    foreach (var p in pool)
                    {
                        if (keys.Contains(p)) continue;
                        var nearest = 1e9;
                        foreach (var e in keys) nearest = math.min(nearest, Distance(p.Position, e.Position));
                        if (nearest > farthest)
                        {
                            farthest = nearest;
                            far = p;
                        }
                    }
                    if (far == null || farthest < MinSpread && keys.Count >= MinKeys) break;
                    keys.Add(far);
                }
            }
            foreach (var k in keys) k.IsKey = true;

            var center = board.xy + board.zw / 2;
            // HTML: resto.sort pela distância ao centro (sort estável, como o OrderBy).
            var rest = vertices.Concat(edges).Where(p => !p.IsKey).OrderBy(p => Distance(p.Position, center)).ToList();
            // HTML: _gwR = clamp((largura_chumbo || 6)·s·1,9, 10, 17).
            var lead = glass.LeadWidth != 0 ? glass.LeadWidth : 6;
            return new SolderPlan(keys, rest, math.clamp(lead * fit.Scale * 1.9, 10, 17));
        }

        private static double Distance(double2 a, double2 b) => JsHypot(a.x - b.x, a.y - b.y);

        /// <summary>
        /// O Math.hypot do V8 (math.tq, MathHypot): divide pelo maior, soma os quadrados com a compensação de Kahan e
        /// multiplica a raiz pelo maior. Juntas espelhadas ficam à mesma distância do centro, e o desempate do sort
        /// estável (a ordem do resto) depende desta última casa, que o √(dx² + dy²) não reproduz.
        /// </summary>
        internal static double JsHypot(double x, double y)
        {
            x = math.abs(x);
            y = math.abs(y);
            var max = math.max(x, y);
            if (max == 0) return 0;
            double sum = 0, compensation = 0;
            Add(x / max);
            Add(y / max);
            return math.sqrt(sum) * max;

            void Add(double n)
            {
                var summand = n * n - compensation;
                var preliminary = sum + summand;
                compensation = preliminary - sum - summand;
                sum = preliminary;
            }
        }

        /// <summary>O Math.hypot do V8 com três valores (D08 · HTML: U9, a distância Lab).</summary>
        internal static double JsHypot(double x, double y, double z)
        {
            x = math.abs(x);
            y = math.abs(y);
            z = math.abs(z);
            var max = math.max(x, math.max(y, z));
            if (max == 0) return 0;
            double sum = 0, compensation = 0;
            Add(x / max);
            Add(y / max);
            Add(z / max);
            return math.sqrt(sum) * max;

            void Add(double n)
            {
                var summand = n * n - compensation;
                var preliminary = sum + summand;
                compensation = preliminary - sum - summand;
                sum = preliminary;
            }
        }
    }
}
