using System;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>C05 · um feixe de sol que sai de um pedaço da janela, na cor do vidro dele (HTML: Fo(cor, x0, x1, y0, y1, z)).</summary>
    [Serializable]
    public struct SunBeam
    {
        [Tooltip("O objeto do feixe; a malha é feita na hora, na direção do sol.")]
        public MeshFilter Filter;

        [Tooltip("De onde ele sai, em metros, no plano da janela.")]
        public Rect Window;

        [Tooltip("A cor do vidro.")]
        public Color Color;

        [Tooltip("Quanto da opacidade da hora ele usa (HTML: 0,3 no branco).")]
        public float Strength;
    }
}
