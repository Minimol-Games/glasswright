using System;
using UnityEngine;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M06.5 · a visita do Sr. Pell amostrada do Glasswright-Pell2.blend a 24 fps (quadros 1–361), já no espaço do
    /// modelo da loja (LookDev_Model). Gerado por M06_5/scripts/u81_montar_visita.cs; não editar à mão.
    /// Os textos das falas são de estudo (pt-BR); na integração viram chaves de localização.
    /// </summary>
    [CreateAssetMenu(menuName = "Glasswright/LookDev/Visita do Pell")]
    public sealed class PellVisitData : ScriptableObject
    {
        [Serializable]
        public sealed class Track
        {
            public string Name;
            public Matrix4x4[] Frames = Array.Empty<Matrix4x4>();
        }

        [Serializable]
        public sealed class Line
        {
            public int Start;
            public int End;
            [TextArea] public string Text;
            [Tooltip("Fala na porta (antes de o Pell aparecer).")] public bool AtDoor;
        }

        public float Fps = 24f;
        public int LastFrame = 360;
        [Tooltip("Quadro em que a carta 3D aparece na mão.")] public int LetterAppears = 214;
        [Tooltip("Quadro em que a carta pousa na bancada.")] public int LetterLands = 258;

        public Matrix4x4[] Steps = Array.Empty<Matrix4x4>();
        public Matrix4x4[] WeightRel = Array.Empty<Matrix4x4>();
        public Track[] Planes = Array.Empty<Track>();
        public Matrix4x4[] Door = Array.Empty<Matrix4x4>();
        public Matrix4x4[] Letter = Array.Empty<Matrix4x4>();
        public Track[] LetterPieces = Array.Empty<Track>();
        public string[] DoorPieces = Array.Empty<string>();
        public int FiberKeys;
        public float[] FiberWeights = Array.Empty<float>();
        public Line[] Lines = Array.Empty<Line>();

        public int FrameCount => Steps.Length;
    }
}
