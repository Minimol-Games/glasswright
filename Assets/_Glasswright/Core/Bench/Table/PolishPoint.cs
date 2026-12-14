using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D07 · um ponto de solda que carrega mais pó de giz no polimento. HTML: mesa._gwPontos, gravado no _terminar da
    /// solda ({ x, y, q, chave, suj }).
    /// </summary>
    public readonly struct PolishPoint
    {
        public PolishPoint(double2 position, bool isKey, bool good, double dirt)
        {
            Position = position;
            IsKey = isKey;
            Good = good;
            Dirt = dirt;
        }

        /// <summary>A posição em px do tabuleiro, a partir da origem dele (HTML: p.x − mesa.ox, p.y − mesa.oy).</summary>
        public double2 Position { get; }

        /// <summary>Junta-chave, que o ferro fecha à mão (HTML: chave).</summary>
        public bool IsKey { get; }

        /// <summary>Gota de nota boa, não limpa (HTML: q === "boa").</summary>
        public bool Good { get; }

        /// <summary>A sujeira que a gota deixou (HTML: suj).</summary>
        public double Dirt { get; }

        /// <summary>
        /// Os pontos de uma solda: as chaves e depois o resto, na posição local do tabuleiro. HTML: o _terminar,
        /// pts = chaves.concat(resto), q = j.q || "limpo", suj = j.suj || 0.
        /// </summary>
        public static List<PolishPoint> From(SolderPlan plan, double2 boardOrigin)
        {
            var points = new List<PolishPoint>(plan.Keys.Count + plan.Rest.Count);
            foreach (var j in plan.Keys) points.Add(Of(j));
            foreach (var j in plan.Rest) points.Add(Of(j));
            return points;

            PolishPoint Of(SolderJoint j) =>
                new PolishPoint(j.Position - boardOrigin, j.IsKey, j.Grade == SolderGrade.Good, j.Dirt);
        }
    }
}
