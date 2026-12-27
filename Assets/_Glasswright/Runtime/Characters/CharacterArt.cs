using System;
using Glasswright.Core.Characters;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UIElements;

namespace Glasswright.Characters
{
    /// <summary>
    /// F01 · os desenhos de um personagem de corpo inteiro, em camadas (Tools/extract/extract-characters.mjs, do
    /// GWRET.svgFull), o nome no balão e a altura dele no cenário.
    /// </summary>
    [Serializable]
    public sealed class CharacterArt
    {
        [SerializeField] private CharacterId _id;

        [Tooltip("O nome no alto do balão (HTML: K2[id].nm)")]
        [SerializeField] private LocalizedString _name;

        [Tooltip("A altura no cenário, em metros (HTML: GWRET.alturaM)")]
        [SerializeField] private float _height = 1.6f;

        [SerializeField] private VectorImage _body;

        [Tooltip("As cabeças, na ordem de CharacterExpression")]
        [SerializeField] private VectorImage[] _heads = new VectorImage[4];

        [Tooltip("As mesmas de olhos fechados; vazia onde a expressão já fecha os olhos")]
        [SerializeField] private VectorImage[] _closedHeads = new VectorImage[4];

        [Tooltip("Opcional: o que vem na frente do corpo, como o Davy")]
        [SerializeField] private VectorImage _front;

        public CharacterId Id => _id;
        public LocalizedString Name => _name;
        public float Height => _height;
        public VectorImage Body => _body;
        public VectorImage Front => _front;

        public VectorImage Head(CharacterExpression expression, bool eyesClosed)
        {
            var closed = eyesClosed ? _closedHeads[(int)expression] : null;
            return closed != null ? closed : _heads[(int)expression];
        }
    }
}
