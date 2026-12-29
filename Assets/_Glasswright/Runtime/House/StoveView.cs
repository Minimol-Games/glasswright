using Glasswright.Core.House;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C02 · o fogão a lenha: a luz da brasa respira enquanto a oficina está à vista e, ao esquentar a chaleira, o vapor
    /// sobe do bico. HTML: me.ovenL e GWchaleira; a conta fica em <see cref="StoveFire"/>.
    /// </summary>
    public sealed class StoveView : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("A luz da brasa, do cômodo.")]
        [SerializeField] private Light _light;

        [Tooltip("As nuvens de vapor, no bico da chaleira, na ordem em que saem.")]
        [SerializeField] private Renderer[] _puffs = new Renderer[0];

        [Tooltip("A cor do vapor (HTML: #fffaf8).")]
        [SerializeField] private Color _steam = new Color(1, 0.98f, 0.973f);

        [Tooltip("O diâmetro da nuvem no tamanho 1, em metros (HTML: raio 0,06).")]
        [SerializeField] private float _size = 0.12f;

        private MaterialPropertyBlock _props;
        private float _spout;
        private double _seconds, _boil;
        private double _rest;

        /// <summary>Movimento reduzido (A10): a luz fica parada e o vapor não sobe.</summary>
        public bool Still { get; set; }

        /// <summary>A chaleira está fervendo.</summary>
        public bool Boiling { get; private set; }

        public Light Light => _light;

        public Renderer[] Puffs => _puffs;

        /// <summary>Esquenta a chaleira; enquanto ela ferve, outro pedido não recomeça (HTML: GWchaleiraBusy).</summary>
        public void Boil()
        {
            if (Boiling || Still) return;
            Boiling = true;
            _boil = 0;
            _rest = StoveFire.Breath(_seconds);
        }

        private void Awake()
        {
            _props = new MaterialPropertyBlock();
            _spout = _puffs[0].transform.localPosition.y;
            Clear();
        }

        // Sair da oficina encerra a fervura (HTML: GWflush).
        private void OnDisable() => Clear();

        private void LateUpdate() => Step(Time.unscaledDeltaTime);

        /// <summary>Anda o fogo e o vapor.</summary>
        internal void Step(double seconds)
        {
            if (Still)
            {
                if (Boiling) Clear();
                Shine(StoveFire.RestLight);
                return;
            }
            _seconds += seconds;
            if (!Boiling)
            {
                Shine(StoveFire.Breath(_seconds));
                return;
            }
            _boil += seconds;
            if (_boil >= StoveFire.BoilSeconds)
            {
                Clear();
                return;
            }
            var progress = StoveFire.Progress(_boil);
            Shine(_rest + StoveFire.BoilLight(progress));
            for (var i = 0; i < _puffs.Length; i++) Place(_puffs[i], StoveFire.PuffAge(progress, i));
        }

        // A luz do three.js dividida por π.
        private void Shine(double intensity) => _light.intensity = (float)(intensity / System.Math.PI);

        private void Place(Renderer puff, double age)
        {
            puff.enabled = age > 0 && age < 1;
            if (!puff.enabled) return;
            var t = puff.transform;
            var at = t.localPosition;
            at.y = _spout + (float)StoveFire.PuffRise(age);
            t.localPosition = at;
            t.localScale = Vector3.one * (_size * (float)StoveFire.PuffScale(age));
            var color = _steam;
            color.a = (float)StoveFire.PuffOpacity(age);
            _props.SetColor(BaseColorId, color);
            puff.SetPropertyBlock(_props);
        }

        private void Clear()
        {
            Boiling = false;
            foreach (var puff in _puffs) puff.enabled = false;
        }
    }
}
