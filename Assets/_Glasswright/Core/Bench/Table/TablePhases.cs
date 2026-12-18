using System;

namespace Glasswright.Core.Bench.Table
{
    /// <summary>
    /// D04 · a barra de fases da mesa (HTML: o4, ra e gwFases): os passos da mesa (preparar, montar, soldar à mão,
    /// polir), o ativo, os que vêm depois dele (trancados) e a parte do montar. Só aparece com dois passos ou mais.
    /// </summary>
    public readonly struct TablePhases : IEquatable<TablePhases>
    {
        private TablePhases(PhaseStep? prep, bool solder, bool polish, PhaseStep active, AssembleSub sub, int ring,
            int rings)
        {
            Prep = prep;
            HasSolder = solder;
            HasPolish = polish;
            Active = active;
            Sub = sub;
            Ring = ring;
            Rings = rings;
        }

        /// <summary>O passo de preparar, se a mesa tem um: limpar ou abrir a caixa (HTML: os()).</summary>
        public PhaseStep? Prep { get; }

        /// <summary>A solda é à mão (HTML: oficio.solda != "automatica").</summary>
        public bool HasSolder { get; }

        /// <summary>A mesa tem polimento (HTML: ftq_temPolir).</summary>
        public bool HasPolish { get; }

        /// <summary>O passo aceso (HTML: O = Ftq.polindo ? "polir" : D.includes(S) ? S : "montar").</summary>
        public PhaseStep Active { get; }

        /// <summary>A parte do montar, só com o montar aceso de verdade (HTML: Z === S && Z === "montar" ? ra()).</summary>
        public AssembleSub Sub { get; }

        /// <summary>O anel do radial, contado de 1 (HTML: min(anelAtivo, nAneis − 1) + 1).</summary>
        public int Ring { get; }

        /// <summary>Os anéis do radial (HTML: nAneis).</summary>
        public int Rings { get; }

        /// <summary>Quantos passos a barra tem.</summary>
        public int Count => (Prep.HasValue ? 1 : 0) + 1 + (HasSolder ? 1 : 0) + (HasPolish ? 1 : 0);

        /// <summary>A barra aparece (HTML: b6.hidden = D.length &lt; 2).</summary>
        public bool Shown => Count >= 2;

        /// <summary>O passo na posição <paramref name="index"/>, da esquerda.</summary>
        public PhaseStep StepAt(int index)
        {
            if (Prep.HasValue)
            {
                if (index == 0) return Prep.Value;
                index--;
            }
            if (index == 0) return PhaseStep.Assemble;
            index--;
            if (HasSolder)
            {
                if (index == 0) return PhaseStep.Solder;
                index--;
            }
            if (HasPolish && index == 0) return PhaseStep.Polish;
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        /// <summary>O passo vem depois do aceso e fica trancado (HTML: gwFases, i &gt; io: aria-disabled).</summary>
        public bool Locked(int index)
        {
            for (var i = 0; i < Count; i++)
                if (StepAt(i) == Active)
                    return index > i;
            return false;
        }

        /// <summary>
        /// A barra da mesa nesta etapa. <paramref name="solderByHand"/> é a solda à mão e <paramref name="polish"/> o
        /// polimento da mesa (HTML: F e ftq_temPolir).
        /// </summary>
        public static TablePhases Of(BenchTable table, BenchStage stage, bool solderByHand, bool polish)
        {
            // HTML: os(): l > 0 (as sujas, sem o "pular" da limpeza) → limpar; o monte da separação manual → caixa.
            PhaseStep? prep = table.Setup.DirtyCount > 0 ? PhaseStep.Clean
                : table.ManualPile && table.Setup.ManualSeparation ? PhaseStep.OpenBox
                : (PhaseStep?)null;
            PhaseStep active;
            switch (stage)
            {
                case BenchStage.Polish:
                    active = PhaseStep.Polish;
                    break;
                case BenchStage.Prepare when prep.HasValue:
                    active = prep.Value;
                    break;
                case BenchStage.Solder when solderByHand:
                    active = PhaseStep.Solder;
                    break;
                default:
                    active = PhaseStep.Assemble;
                    break;
            }
            var sub = AssembleSub.None;
            int ring = 0, rings = 0;
            if (stage == BenchStage.Assemble)
            {
                // HTML: subfase(): estrutura → chumbo/vidro pela rede; radial → anel.
                if (table.Kind == Cuts.CutKind.Structure)
                    sub = table.LeadNetworkComplete ? AssembleSub.Glass : AssembleSub.Lead;
                else if (table.Kind == Cuts.CutKind.Radial)
                {
                    sub = AssembleSub.Ring;
                    rings = table.RingCount;
                    ring = Math.Min(table.ActiveRing, rings - 1) + 1;
                }
            }
            return new TablePhases(prep, solderByHand, polish, active, sub, ring, rings);
        }

        /// <inheritdoc />
        public bool Equals(TablePhases o) => Prep == o.Prep && HasSolder == o.HasSolder && HasPolish == o.HasPolish &&
                                             Active == o.Active && Sub == o.Sub && Ring == o.Ring && Rings == o.Rings;

        /// <inheritdoc />
        public override bool Equals(object obj) => obj is TablePhases o && Equals(o);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(Prep, HasSolder, HasPolish, Active, Sub, Ring, Rings);
    }
}
