using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C09 · a régua dobrável de buxo na cena: quatro pernas de 15 cm que aparecem uma a uma para cima, com as dobradiças
    /// de latão, sobre o pé com o esquadro de ferro (HTML: reg e setRegua).
    /// </summary>
    public sealed class FoldingRuleView : MonoBehaviour
    {
        /// <summary>O comprimento de cada perna, em metros.</summary>
        public const float LegLength = 0.15f;

        private static readonly int BaseMapSt = Shader.PropertyToID("_BaseMap_ST");

        [Tooltip("As pernas, de baixo para cima, com o pivô na base e 1 de escala y = 15 cm (HTML: reg.segs).")]
        [SerializeField] private Renderer[] _legs = new Renderer[4];

        [Tooltip("As dobradiças entre as pernas (HTML: reg.hing).")]
        [SerializeField] private GameObject[] _hinges = new GameObject[3];

        private MaterialPropertyBlock _block;

        /// <summary>Quanto a régua está desdobrada, em metros.</summary>
        public float Length { get; private set; }

        /// <summary>Desdobra a régua (HTML: setRegua). A textura tem as quatro pernas empilhadas, de baixo para cima.</summary>
        public void SetLength(float meters)
        {
            Length = Mathf.Max(0, meters);
            _block ??= new MaterialPropertyBlock();
            for (var i = 0; i < _legs.Length; i++)
            {
                var shown = Mathf.Clamp((Length - LegLength * i) / LegLength, 0.001f, 1);
                _legs[i].enabled = Length > LegLength * i + 0.0005f;
                _legs[i].transform.parent.localScale = new Vector3(1, shown, 1);
                _block.SetVector(BaseMapSt, new Vector4(1, shown / _legs.Length, 0, (float)i / _legs.Length));
                _legs[i].SetPropertyBlock(_block);
            }
            for (var i = 0; i < _hinges.Length; i++) _hinges[i].SetActive(Length > LegLength * (i + 1) + 0.0005f);
        }
    }
}
