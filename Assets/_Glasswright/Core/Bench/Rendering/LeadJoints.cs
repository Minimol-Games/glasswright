using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Rendering
{
    /// <summary>
    /// D13 · grafo das juntas da rede de chumbo: funde os vértices das regiões a menos de 1,6 px do desenho e marca
    /// onde vai um nó de solda. HTML: bancada v0 (cacheado em _grafoJuntas), usado pelo Le para os nós do chumbo.
    /// </summary>
    public static class LeadJoints
    {
        /// <summary>Distância (px do desenho) abaixo da qual dois vértices são o mesmo, e um vértice toca a silhueta.</summary>
        public const double MergeDistance = 1.6;

        private const int CellSize = 2;

        /// <summary>Os nós na ordem em que o HTML os cria (regiões em ordem, vértices em ordem).</summary>
        public static List<LeadNode> Build(StainedGlass glass)
        {
            var nodes = new List<LeadNode>();
            var grid = new Dictionary<(int, int), List<int>>();
            for (var r = 0; r < glass.Regions.Count; r++)
            {
                var pts = glass.Regions[r].Points;
                var ids = new int[pts.Length];
                for (var i = 0; i < pts.Length; i++) ids[i] = Find(nodes, grid, pts[i]);
                foreach (var id in ids) nodes[id].Regions.Add(r);
                for (var i = 0; i < ids.Length; i++)
                {
                    int a = ids[i], b = ids[(i + 1) % ids.Length];
                    if (a == b) continue;
                    nodes[a].Neighbors.Add(b);
                    nodes[b].Neighbors.Add(a);
                }
            }
            foreach (var n in nodes)
                n.IsJoint = n.Regions.Count >= 3 || n.Regions.Count == 2 && TouchesSilhouette(glass.Silhouette, n.Position);
            return nodes;
        }

        /// <summary>O nó a menos de 1,6 do ponto, procurando nas 3×3 células em volta, ou um nó novo.</summary>
        private static int Find(List<LeadNode> nodes, Dictionary<(int, int), List<int>> grid, double2 p)
        {
            int cx = (int)math.floor(p.x / CellSize), cy = (int)math.floor(p.y / CellSize);
            for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                {
                    if (!grid.TryGetValue((cx + dx, cy + dy), out var cell)) continue;
                    foreach (var id in cell)
                    {
                        var q = nodes[id].Position;
                        if (Polygons.Hypot(q.x - p.x, q.y - p.y) < MergeDistance) return id;
                    }
                }
            var created = nodes.Count;
            nodes.Add(new LeadNode(p));
            if (!grid.TryGetValue((cx, cy), out var list)) grid[(cx, cy)] = list = new List<int>();
            list.Add(created);
            return created;
        }

        private static bool TouchesSilhouette(double2[] silhouette, double2 p)
        {
            for (var i = 0; i < silhouette.Length; i++)
            {
                double2 a = silhouette[i], b = silhouette[(i + 1) % silhouette.Length];
                if (Polygons.DistanceToSegment(p.x, p.y, a.x, a.y, b.x, b.y) < MergeDistance) return true;
            }
            return false;
        }
    }
}
