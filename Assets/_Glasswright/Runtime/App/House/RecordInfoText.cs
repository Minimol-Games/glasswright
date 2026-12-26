using System;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    /// <summary>C17 · o que o cavalete e o catálogo contam de um disco (HTML: NV.DISCOS).</summary>
    [Serializable]
    internal struct RecordInfoText
    {
        [Tooltip("Id do disco (oficina, padaria…).")]
        public string Id;

        [Tooltip("Quem toca: \"piano e violino\".")]
        public LocalizedString Players;

        [Tooltip("A gravadora, o número e o rótulo.")]
        public LocalizedString Label;

        [Tooltip("O que o catálogo diz do disco (E04; HTML: descricao).")]
        public LocalizedString About;

        [Tooltip("O desenho do envelope (E04; HTML: capa).")]
        public LocalizedString Cover;
    }
}
