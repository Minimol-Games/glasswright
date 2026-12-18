using System;
using UnityEngine;

namespace Glasswright.LookDev
{
    /// <summary>
    /// M06 · modelo do giro da cabeça pelas bordas, sem cena: recebe o ponteiro normalizado e o tempo do quadro e
    /// devolve o desvio horizontal (yaw) e vertical (pitch) em graus, limitados. Separado do componente para ser
    /// testado a 30, 60 e 120 fps com os mesmos números.
    /// </summary>
    public sealed class HeadLookMotion
    {
        [Serializable]
        public sealed class Settings
        {
            [Tooltip("Fração de cada margem lateral que gira a cabeça. O centro fica neutro.")]
            [Range(0.02f, 0.25f)] public float EdgeBand = 0.08f;

            [Tooltip("Fração das margens de cima e de baixo que inclina a cabeça.")]
            [Range(0.02f, 0.25f)] public float VerticalBand = 0.08f;

            [Tooltip("Tempo de permanência na borda antes de começar a girar (s).")]
            [Range(0f, 0.5f)] public float Dwell = 0.1f;

            [Tooltip("Velocidade máxima do giro horizontal (°/s). Testar 12, 18 e 24.")]
            [Range(4f, 40f)] public float MaxYawSpeed = 18f;

            [Tooltip("Velocidade máxima da inclinação vertical (°/s).")]
            [Range(2f, 30f)] public float MaxPitchSpeed = 9f;

            [Tooltip("Tempo para ir de parado à velocidade máxima (s).")]
            [Range(0.01f, 1f)] public float Accelerate = 0.18f;

            [Tooltip("Tempo para frear da velocidade máxima a zero (s).")]
            [Range(0.01f, 1f)] public float Decelerate = 0.12f;

            [Tooltip("Graus antes do limite em que o giro começa a frear sozinho, para não bater seco.")]
            [Range(0f, 8f)] public float SoftLimit = 3f;

            [Tooltip("Quanto a cabeça pode olhar para cima a partir da pose de cada ponta (°).")]
            [Range(0f, 15f)] public float PitchUp = 5f;

            [Tooltip("Quanto a cabeça pode olhar para baixo a partir da pose de cada ponta (°).")]
            [Range(0f, 15f)] public float PitchDown = 6f;

            [Tooltip("Multiplica as velocidades (conforto).")]
            [Range(0.25f, 2f)] public float Sensitivity = 1f;

            [Tooltip("Duração da volta ao centro (s).")]
            [Range(0.1f, 2f)] public float RecenterTime = 0.45f;
        }

        private readonly Settings _s;
        private float _dwellX, _dwellY;
        private float _recenterT = -1f;
        private float _fromYaw, _fromPitch;

        public HeadLookMotion(Settings settings) => _s = settings ?? throw new ArgumentNullException(nameof(settings));

        /// <summary>Desvio horizontal atual, negativo à esquerda (°).</summary>
        public float Yaw { get; private set; }

        /// <summary>Desvio vertical atual, positivo para baixo como o eixo X da Unity (°).</summary>
        public float Pitch { get; private set; }

        public float YawSpeed { get; private set; }

        public float PitchSpeed { get; private set; }

        public bool Recentering => _recenterT >= 0f;

        /// <summary>Em movimento (giro, freada ou volta ao centro).</summary>
        public bool Moving => Recentering || Mathf.Abs(YawSpeed) > 0.01f || Mathf.Abs(PitchSpeed) > 0.01f;

        /// <summary>Coloca a cabeça num olhar salvo, parada.</summary>
        public void Set(float yaw, float pitch, float minYaw, float maxYaw)
        {
            Yaw = Mathf.Clamp(yaw, minYaw, maxYaw);
            Pitch = Mathf.Clamp(pitch, -_s.PitchUp, _s.PitchDown);
            Stop();
        }

        /// <summary>Para na hora e zera a velocidade residual (perda de foco, UI modal, arrasto, troca de cômodo).</summary>
        public void Stop()
        {
            YawSpeed = PitchSpeed = 0f;
            _dwellX = _dwellY = 0f;
            _recenterT = -1f;
        }

        public void Recenter()
        {
            Stop();
            _fromYaw = Yaw;
            _fromPitch = Pitch;
            _recenterT = 0f;
        }

        /// <summary>
        /// Avança um quadro. <paramref name="pointer"/> é a posição no retângulo da câmera em 0–1, ou null quando o
        /// giro está pausado; nesse caso a velocidade é zerada sem freada.
        /// </summary>
        public void Step(float dt, Vector2? pointer, float minYaw, float maxYaw)
        {
            if (dt <= 0f) return;
            if (Recentering)
            {
                _recenterT += dt / _s.RecenterTime;
                var k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_recenterT));
                Yaw = Mathf.Lerp(_fromYaw, 0f, k);
                Pitch = Mathf.Lerp(_fromPitch, 0f, k);
                if (_recenterT >= 1f) _recenterT = -1f;
                return;
            }
            if (pointer == null)
            {
                Stop();
                return;
            }

            var p = pointer.Value;
            var wantX = EdgeDrive(p.x, _s.EdgeBand, ref _dwellX, dt);
            var wantY = EdgeDrive(p.y, _s.VerticalBand, ref _dwellY, dt);

            // Ponteiro embaixo (y perto de 0) olha para baixo: pitch positivo.
            var targetYaw = wantX * _s.MaxYawSpeed * _s.Sensitivity;
            var targetPitch = -wantY * _s.MaxPitchSpeed * _s.Sensitivity;

            YawSpeed = Approach(YawSpeed, targetYaw, _s.MaxYawSpeed * _s.Sensitivity, dt);
            PitchSpeed = Approach(PitchSpeed, targetPitch, _s.MaxPitchSpeed * _s.Sensitivity, dt);

            // A freada perto do limite só escala o deslocamento deste quadro, sem acumular na velocidade guardada.
            var yawStep = YawSpeed * SoftFactor(Yaw, YawSpeed, minYaw, maxYaw);
            var pitchStep = PitchSpeed * SoftFactor(Pitch, PitchSpeed, -_s.PitchUp, _s.PitchDown);

            Yaw = Integrate(Yaw, yawStep, dt, minYaw, maxYaw, out var yawHit);
            Pitch = Integrate(Pitch, pitchStep, dt, -_s.PitchUp, _s.PitchDown, out var pitchHit);
            if (yawHit) YawSpeed = 0f;
            if (pitchHit) PitchSpeed = 0f;
        }

        // −1…1: quanto o ponteiro entrou na faixa (0 na borda interna, 1 na beira), com entrada suave e permanência.
        private float EdgeDrive(float v, float band, ref float dwell, float dt)
        {
            float depth = 0f, sign = 0f;
            if (v < band) { depth = (band - v) / band; sign = -1f; }
            else if (v > 1f - band) { depth = (v - (1f - band)) / band; sign = 1f; }
            if (sign == 0f)
            {
                dwell = 0f;
                return 0f;
            }
            dwell += dt;
            if (dwell < _s.Dwell) return 0f;
            depth = Mathf.Clamp01(depth);
            // Velocidade cresce suave com a proximidade da beira; um piso de 25% evita giro imperceptível na entrada.
            return sign * Mathf.Lerp(0.25f, 1f, depth * depth * (3f - 2f * depth));
        }

        // Rampas lineares de velocidade: acelera em Accelerate, freia em Decelerate, sem ultrapassar o alvo.
        private float Approach(float speed, float target, float max, float dt)
        {
            var braking = Mathf.Abs(target) < Mathf.Abs(speed) || Mathf.Sign(target) != Mathf.Sign(speed) && speed != 0f;
            var rate = max / (braking ? _s.Decelerate : _s.Accelerate);
            return Mathf.MoveTowards(speed, target, rate * dt);
        }

        private float SoftFactor(float angle, float speed, float min, float max)
        {
            if (_s.SoftLimit <= 0f || speed == 0f) return 1f;
            var room = speed > 0f ? max - angle : angle - min;
            return Mathf.Clamp(room / _s.SoftLimit, 0.15f, 1f);
        }

        private static float Integrate(float angle, float speed, float dt, float min, float max, out bool hit)
        {
            var next = angle + speed * dt;
            hit = next <= min || next >= max;
            return Mathf.Clamp(next, min, max);
        }
    }
}
