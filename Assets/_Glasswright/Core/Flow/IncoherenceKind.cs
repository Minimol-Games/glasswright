namespace Glasswright.Core.Flow
{
    /// <summary>Tipos de incoerência (HTML: NV.incoerencias, com os embrulhos da galeria L23992 e L24102).</summary>
    public enum IncoherenceKind
    {
        /// <summary>"orfa": a carta chegou mas não está no correio nem no quadro.</summary>
        OrphanLetter,

        /// <summary>"guardaViva": carta no quadro que já foi aceita.</summary>
        GuardedButAccepted,

        /// <summary>"correioVelho": carta de encomenda no correio que já foi aceita.</summary>
        StaleMail,

        /// <summary>"aceitaOrfa": encomenda aceita que não é a atual.</summary>
        AcceptedOrphan,

        /// <summary>"curEntregue": a encomenda atual já foi entregue.</summary>
        CurrentDelivered,

        /// <summary>"curSemEstado": a encomenda atual não está aceita, medida nem montada.</summary>
        CurrentWithoutStage,

        /// <summary>"aceitaSemCur": marcada como aceita sem encomenda atual.</summary>
        AcceptedWithoutCurrent,

        /// <summary>"galSemVitral": a prancha da mesa é de um vitral que não existe.</summary>
        BoardWithoutStainedGlass,

        /// <summary>"galMesaOcupada": a prancha (ainda sem painel) divide a mesa com os painéis de um cliente.</summary>
        BoardOnBusyTable,

        /// <summary>"galEstado": a prancha está num estado inválido.</summary>
        BoardInvalidStage,

        /// <summary>"galLibAtras": a galeria já devia estar liberada (batida ≥ 2).</summary>
        GalleryUnlockLate,

        /// <summary>"semBeat": save sem batida da agenda.</summary>
        MissingBeat,
    }
}
