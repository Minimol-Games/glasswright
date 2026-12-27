using Unity.Mathematics;

namespace Glasswright.Core.Characters
{
    /// <summary>
    /// F01 · o respirar dos personagens: 3,6 s, do repouso (0) ao peito cheio (1) e de volta, com partida e chegada
    /// suaves. HTML: gwRetResp, gwRetRespF e gwRetResp2.
    /// </summary>
    public static class BreathCycle
    {
        public const double Seconds = 3.6;

        public static double At(double elapsed) => 0.5 - 0.5 * math.cos(2 * math.PI_DBL * elapsed / Seconds);
    }
}
