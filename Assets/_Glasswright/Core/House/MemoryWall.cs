using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// C16 · a parede de memórias: três vagas de foto em cima (as janelas entregues na cidade) e três de carta embaixo
    /// (os agradecimentos de fora), na ordem em que chegaram. HTML: ln("memorias"), NV.wallAt.
    /// </summary>
    public static class MemoryWall
    {
        /// <summary>As vagas da parede (HTML: n.slots).</summary>
        public const int SlotCount = 6;

        /// <summary>As de foto são as primeiras; as outras são de carta (HTML: k &lt; 3).</summary>
        public const int PhotoSlots = 3;

        public static bool IsPhotoSlot(int slot) => slot < PhotoSlots;

        /// <summary>O que está na vaga, ou null se ela ainda está tracejada (HTML: NV.wallAt(k)).</summary>
        public static WallItem ItemAt(GameState s, int slot)
        {
            var at = slot % PhotoSlots;
            foreach (var item in s.Wall)
                if (item.IsPhoto == IsPhotoSlot(slot) && at-- == 0) return item;
            return null;
        }

        /// <summary>
        /// A encomenda que vai preencher a vaga vazia, se a carta dela já chegou; null mostra só "ainda por chegar".
        /// HTML: pend[k % 3 − ex], com de.o[eid].
        /// </summary>
        public static string ExpectedOrder(GameState s, IGameContent c, int slot)
        {
            if (ItemAt(s, slot) != null) return null;
            var onTheWall = 0;
            foreach (var item in s.Wall)
                if (item.IsPhoto == IsPhotoSlot(slot)) onTheWall++;
            var at = slot % PhotoSlots - onTheWall;
            foreach (var id in Orders(c, slot))
            {
                var arrived = s.Orders.Has(id);
                if (arrived && s.Orders[id] == OrderStage.Delivered) continue;
                if (at-- == 0) return arrived ? id : null;
            }
            return null;
        }

        /// <summary>A vaga que recebe o foco ao abrir: a do último item preso, ou −1 com a parede vazia (HTML: pri).</summary>
        public static int LatestSlot(GameState s)
        {
            if (s.Wall.Count == 0) return -1;
            var last = s.Wall[s.Wall.Count - 1];
            for (var k = 0; k < SlotCount; k++)
                if (ItemAt(s, k) == last) return k;
            return -1;
        }

        /// <summary>A vaga com a foto da encomenda, ou −1 (HTML: o sl de n.focusEid, só com t === "foto").</summary>
        public static int PhotoSlotOf(GameState s, string orderId)
        {
            for (var k = 0; k < PhotoSlots; k++)
                if (ItemAt(s, k) is { } item && item.OrderId == orderId) return k;
            return -1;
        }

        // HTML: ["E01", "E02", "E05"] nas fotos e ["E03", "E06", "E09"] nas cartas, na ordem de NV.ordem.
        private static IEnumerable<string> Orders(IGameContent c, int slot)
        {
            foreach (var id in c.OrderSequence)
                if (c.IsCityOrder(id) == IsPhotoSlot(slot)) yield return id;
        }
    }
}
