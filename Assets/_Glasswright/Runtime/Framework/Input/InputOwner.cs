using System;
using UnityEngine;

namespace Glasswright.Framework.Input
{
    /// <summary>
    /// A04 · dono do clique da cena 3D (HTML: GWINPUT, app.js L1018):
    /// (1) qualquer camada de UI aberta é dona do clique, que nunca chega ao raycast;
    /// (2) o gesto que fecha uma camada não vaza: o soltar segue o que valia no aperto;
    /// (3) a cena só aceita clique com a câmera parada.
    /// Quem abre uma camada guarda o <see cref="IDisposable"/> e o descarta ao fechar.
    /// </summary>
    public sealed class InputOwner
    {
        /// <summary>Distância que transforma o gesto em arrasto (v9.3 Q1 #1: 14 px).</summary>
        public const float DragThresholdPixels = 14f;

        private readonly int[] _open = new int[Enum.GetValues(typeof(InputLayer)).Length];

        /// <summary>Sem troca de cômodo/tela e sem movimento curto de câmera em curso (GWINPUT.camOk); a câmera informa.</summary>
        public bool CameraStill { get; set; } = true;

        /// <summary>O gesto atual (ou o último), registrado no aperto.</summary>
        public InputGesture Gesture { get; private set; }

        /// <summary>A camada aberta de maior prioridade, ou null (GWINPUT.topo).</summary>
        public InputLayer? Top
        {
            get
            {
                for (var i = 0; i < _open.Length; i++)
                    if (_open[i] > 0) return (InputLayer)i;
                return null;
            }
        }

        /// <summary>Abre uma camada; descartar o retorno fecha (uma vez só).</summary>
        public IDisposable Open(InputLayer layer)
        {
            _open[(int)layer]++;
            return new Handle(this, layer);
        }

        /// <summary>Aperto ou movimento sobre a cena: o evento é da cena? (GWINPUT.cena).</summary>
        public bool SceneAccepts(bool onScene) => onScene && Top == null && CameraStill;

        /// <summary>Aperto do ponteiro, em qualquer lugar: registra o gesto com o que vale agora.</summary>
        public void PointerDown(bool onScene, Vector2 position) =>
            Gesture = new InputGesture(SceneAccepts(onScene), Top, CameraStill, position);

        /// <summary>Movimento com o botão apertado além de 14 px marca o gesto como arrasto.</summary>
        public void PointerMove(Vector2 position, bool pressed)
        {
            var g = Gesture;
            if (g == null || g.Drag || !pressed) return;
            if (Vector2.Distance(position, g.Start) > DragThresholdPixels) g.Drag = true;
        }

        /// <summary>
        /// Soltar (<paramref name="isClick"/> false) ou clique: conta para a cena só se o gesto inteiro começou limpo
        /// nela. O clique não conta com a pausa aberta nem depois de um arrasto (GWINPUT.clique).
        /// </summary>
        public bool SceneClick(bool onScene, bool isClick)
        {
            var g = Gesture;
            return g != null && g.Scene && onScene
                   && !(isClick && Top == InputLayer.Pause)
                   && !(isClick && g.Drag);
        }

        private void Close(InputLayer layer)
        {
            if (_open[(int)layer] > 0) _open[(int)layer]--;
        }

        private sealed class Handle : IDisposable
        {
            private InputOwner _owner;
            private readonly InputLayer _layer;

            public Handle(InputOwner owner, InputLayer layer)
            {
                _owner = owner;
                _layer = layer;
            }

            public void Dispose()
            {
                _owner?.Close(_layer);
                _owner = null;
            }
        }
    }
}
