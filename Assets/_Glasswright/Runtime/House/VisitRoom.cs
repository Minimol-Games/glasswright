using Glasswright.Framework.Picking;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C07 · um cômodo de cliente montado para a visita: a janela quebrada, que leva à medição, e o objeto de história
    /// (o gato, a bola do Davy, a corda do sino). HTML: buildClient(room), H.boards e H.story.
    /// </summary>
    public sealed class VisitRoom : MonoBehaviour
    {
        [Tooltip("O cômodo, o mesmo nome do HTML: cozinha, sala ou capela (NV.cidade).")]
        [SerializeField] private string _id;

        [Tooltip("A janela quebrada: \"Medir a janela\" depois da conversa (HTML: H.boards).")]
        [SerializeField] private Hotspot _window;

        [Tooltip("O objeto de história, com o verbo e a fala do cliente no hotspot (HTML: H.story, storyVerb, storyLine).")]
        [SerializeField] private Hotspot _story;

        public string Id => _id;
        public Hotspot Window => _window;
        public Hotspot Story => _story;
    }
}
