using System.Collections.Generic;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · como a mesa abre: a semente da mesa e as opções que mudam o espalhar e o encaixe (HTML: o objeto passado
    /// ao new C7 e as opções lidas por ele). Os padrões são os do HTML.
    /// </summary>
    public sealed class TableSetup
    {
        /// <summary>Semente dos giros, viradas e da arrumação (HTML: sementeMesa).</summary>
        public uint Seed { get; set; }

        /// <summary>
        /// Semente da encomenda, que sorteia o restauro parcial e as peças sujas (HTML: semente, C2(semente) no
        /// _inicial).
        /// </summary>
        public uint PieceSeed { get; set; }

        /// <summary>Restauro parcial: % do vidro que já vem no lugar (HTML: parcial, M2.parcial).</summary>
        public int PartialPercent { get; set; }

        /// <summary>Quantas peças de vidro chegam sujas (HTML: sujas, M2.sujas; 0 com oficio.limpeza "pular").</summary>
        public int DirtyCount { get; set; }

        /// <summary>O tipo da sujeira das peças, pelo cômodo do cliente (HTML: sujeiraTipo, D03).</summary>
        public DirtKind DirtKind { get; set; }

        /// <summary>
        /// A sujeira mantida ao recomeçar o vitral, por índice de peça: o texto da máscara (<see cref="DirtMask.ToText"/>)
        /// ou null para a peça já limpa. Só vale para as peças que chegam sujas; null quando a mesa não foi recomeçada
        /// (HTML: sujeiraMantida, de v.sujeiraAtual(); 0 para a limpa).
        /// </summary>
        public IReadOnlyDictionary<int, string> KeptDirt { get; set; }

        /// <summary>A sementeMesa de uma encomenda com a semente <paramref name="seed"/> (HTML: aceitar).</summary>
        public static uint TableSeedFor(uint seed) => seed ^ 1540483477u;

        /// <summary>D04 · a mesa guardada no meio, para retomar; null abre do começo (HTML: salvo).</summary>
        public BenchTableSave Saved { get; set; }

        /// <summary>Peças chegam giradas (HTML: mesa.rotacao "ligada").</summary>
        public bool Rotation { get; set; } = true;

        /// <summary>Parte das peças chega virada (HTML: mesa.viradas "ligada").</summary>
        public bool Flips { get; set; } = true;

        /// <summary>
        /// Blocos fora da moldura: vizinhas soltas na posição certa grudam e andam juntas (HTML: mesa.blocos, que vem
        /// desligada; ligada nos presets Purista e Mestre e na mesa Desafio).
        /// </summary>
        public bool Clusters { get; set; }

        /// <summary>As peças ficam num monte para a separação à mão (HTML: oficio.separacao "manual").</summary>
        public bool ManualSeparation { get; set; }

        /// <summary>Movimento reduzido: sem a saída da caixa e sem o assentar (HTML: R.movReduzido).</summary>
        public bool ReducedMotion { get; set; }

        /// <summary>Mesa grande para muitas peças (HTML: mesa.legiveis "ligadas").</summary>
        public bool LegibleTables { get; set; } = true;

        /// <summary>Folga do encaixe (HTML: mesa.encaixe).</summary>
        public SnapTolerance Snap { get; set; } = SnapTolerance.Normal;

        /// <summary>Faixa do objetivo no alto da mesa, que as peças evitam (HTML: o.objetivo).</summary>
        public bool Objective { get; set; }

        /// <summary>Pires de ferramentas ao pé do tabuleiro, que as peças evitam (HTML: o.pires).</summary>
        public bool Saucer { get; set; }

        /// <summary>Reserva à esquerda para o painel do tutorial (HTML: o.ftqReserva).</summary>
        public bool Reserve { get; set; }

        /// <summary>H · o canto que as peças evitam ao espalhar (HTML: streamer.canto).</summary>
        public CameraCorner CameraCorner { get; set; }

        /// <summary>D08 · a opção da referência (HTML: mesa.referencia); a mesa abre com ela à vista.</summary>
        public ReferenceMode Reference { get; set; }

        /// <summary>Janela da referência aberta no canto, que as peças evitam (HTML: refModo "janela").</summary>
        public bool ReferenceWindow { get; set; }

        /// <summary>
        /// "Radial com foco": no radial, as peças dos anéis depois do ativo ficam esmaecidas (HTML: mesa.radial_foco,
        /// padrão "desligado").
        /// </summary>
        public bool RadialFocus { get; set; }

        /// <summary>
        /// Só para os testes: as máscaras de 10 px de cada peça (por índice) que a arrumação em grade usa no lugar de
        /// <see cref="TablePieceMask"/>, para conferir a grade com as células do canvas do HTML (Docs/desvios.md, D04).
        /// </summary>
        internal IReadOnlyList<List<int2>> GridMasks { get; set; }
    }
}
