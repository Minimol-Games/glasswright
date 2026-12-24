using System.Collections.Generic;
using Unity.Mathematics;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C12 · o que o desenho do mapa de Merrowby sorteia: as manchas do papel, as casas de fundo e as árvores da margem,
    /// com os mesmos geradores do HTML (LCG 9301/49297/233280 com semente 11; Park–Miller 16807 com semente 7), e as
    /// ruas. HTML: cw (a planta 1500×920), GWRUAS, GWCASAS e Sf.
    /// </summary>
    public static class TownMapPlan
    {
        /// <summary>Tamanho do canvas, em pixels (HTML: ft(1500, 920, cw)).</summary>
        public const double CanvasWidth = 1500, CanvasHeight = 920;

        /// <summary>Tamanho do mapa na mesa, em metros (HTML: V0, H0).</summary>
        public const double MapWidth = 1.5, MapHeight = 0.92;

        /// <summary>As ruas, em coordenadas do mapa (HTML: GWRUAS); as 3 primeiras são as largas.</summary>
        public static readonly double2[][] Streets =
        {
            new[] { new double2(-0.75, 0.2), new double2(-0.3, 0.17), new double2(0.1, 0.21), new double2(0.5, 0.2), new double2(0.75, 0.22) },
            new[] { new double2(-0.75, -0.08), new double2(-0.4, -0.04), new double2(0, -0.1), new double2(0.46, -0.14), new double2(0.75, -0.1) },
            new[] { new double2(-0.75, -0.33), new double2(-0.2, -0.3), new double2(0.3, -0.36), new double2(0.75, -0.32) },
            new[] { new double2(-0.4, -0.46), new double2(-0.4, 0.18) },
            new[] { new double2(-0.1, -0.46), new double2(-0.06, -0.1), new double2(-0.1, 0.2) },
            new[] { new double2(0.2, -0.46), new double2(0.2, 0.2) },
            new[] { new double2(0.46, -0.46), new double2(0.46, -0.14), new double2(0.5, 0.2) },
        };

        // HTML: base de cada casa-chave = Sf (x, z) + GWCASAS (dx, dz) − 0,05 em z ("est" fica de fora).
        private static readonly double2[] KeyHouses =
        {
            new double2(-0.4 - 0.085, -0.1 - 0.002 - 0.05),
            new double2(0.1 - 0.075, 0.14 + 0.008 - 0.05),
            new double2(-0.18 - 0.07, -0.3 + 0.135 - 0.05),
            new double2(0.46 - 0.105, -0.2 + 0.006 - 0.05),
            new double2(0.62 - 0.075, 0.2 - 0.02 - 0.05),
        };

        /// <summary>A escala do desenho das casas-chave (HTML: GWcasa(n, …, 1.32)).</summary>
        public const double KeyHouseScale = 1.32;

        /// <summary>
        /// As casas-chave, na ordem do Sf, com a base em pixels: x = i(Sf.x + dx), y = s(Sf.z + dz) (HTML: cw, laço
        /// "casas-chave" com GWCASAS).
        /// </summary>
        public static readonly MapKeyHouse[] KeyHouseSites =
        {
            new MapKeyHouse(TownMap.Home, "ofi", X(-0.4 - 0.085), Y(-0.1 - 0.002)),
            new MapKeyHouse("E01", "pad", X(0.1 - 0.075), Y(0.14 + 0.008)),
            new MapKeyHouse("E02", "davy", X(-0.18 - 0.07), Y(-0.3 + 0.135)),
            new MapKeyHouse(TownMap.GlassCo, "glass", X(0.46 - 0.105), Y(-0.2 + 0.006)),
            new MapKeyHouse("E05", "cap", X(0.62 - 0.075), Y(0.2 - 0.02)),
        };

        /// <summary>x do mapa → pixel do canvas (HTML: i).</summary>
        public static double X(double u) => (u / MapWidth + 0.5) * CanvasWidth;

        /// <summary>z do mapa → pixel do canvas (HTML: s).</summary>
        public static double Y(double u) => (u / MapHeight + 0.5) * CanvasHeight;

        /// <summary>
        /// As 900 manchas do papel (Value = opacidade) e as casas de fundo (Value = índice da cor do telhado), na ordem
        /// do HTML: as casas seguem a mesma sequência do gerador, depois das manchas.
        /// </summary>
        public static void Paper(List<MapMark> specks, List<MapMark> houses)
        {
            double r = 11;
            double Next() => (r = (r * 9301 + 49297) % 233280) / 233280;
            for (var u = 0; u < 900; u++)
            {
                var alpha = Next() * 0.05;
                var x = Next() * CanvasWidth;
                var y = Next() * CanvasHeight;
                var w = 2 + Next() * 14;
                var h = 1 + Next() * 3;
                specks?.Add(new MapMark(x, y, w, h, alpha));
            }
            for (var u = 0; u < 150; u++)
            {
                var d = -0.72 + Next() * 1.44;
                var p = -0.44 + Next() * 0.62;
                Next();
                var w = 10 + Next() * 22;
                var h = 8 + Next() * 14;
                if (NearKeyHouse(d, p)) continue;
                houses?.Add(new MapMark(X(d), Y(p), w * 1.3, h * 1.2 + 6, u % 3));
            }
        }

        /// <summary>As 16 árvores da margem do canal, em pixels (HTML: rt = 7, ra Park–Miller).</summary>
        public static void Trees(List<MapMark> trees)
        {
            double rt = 7;
            double Next() => (rt = (rt * 16807) % 2147483647) / 2147483647;
            for (var u = 0; u < 16; u++)
            {
                var x = X(-0.72 + Next() * 1.44);
                var y = Y(0.24 + Next() * 0.05);
                trees.Add(new MapMark(x, y, 0, 0, 0));
            }
        }

        private static bool NearKeyHouse(double d, double p)
        {
            foreach (var q in KeyHouses)
                if (math.abs(q.x - d) < 0.1 && math.abs(q.y - p) < 0.11) return true;
            return false;
        }
    }
}
