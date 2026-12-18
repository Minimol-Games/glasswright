using Glasswright.Core.State;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D11 · a regra da barra do topo da mesa (HTML: .t06-topo): o contador de peças e o relógio que se esconde com um
    /// clique, lembrado no save (HTML: f.s.flags.relogioOculto).
    /// </summary>
    public static class TableTopBar
    {
        /// <summary>O contador da mesa (HTML: Y2: p.t06.contador(v.feitas + A, v.pecas.length), p.t06.jaNoLugar(A)).</summary>
        public static TableCounter Counter(BenchTable table)
        {
            int placed = 0, fixedPieces = 0;
            var pieces = table.Pieces;
            for (var i = 0; i < pieces.Count; i++) // sem enumerador: roda a cada quadro
            {
                var p = pieces[i];
                if (p.Placed) placed++;
                if (p.Fixed) fixedPieces++;
            }
            return new TableCounter(placed, table.Pieces.Count, fixedPieces);
        }

        /// <summary>O clique no relógio o esconde ou mostra (HTML: relogioOculto = !relogioOculto, f.salvar()).</summary>
        public static bool ToggleClock(GameState state)
        {
            state.ClockHidden = !state.ClockHidden;
            return state.ClockHidden;
        }

        /// <summary>Os segundos inteiros que o relógio mostra (HTML: T2, Math.floor(h1)).</summary>
        public static int ClockSeconds(TableTimer timer) => (int)System.Math.Floor(timer.Seconds);
    }
}
