using System;
using Glasswright.Core.House;
using Glasswright.Core.State;
using UnityEngine;

namespace Glasswright.House
{
    /// <summary>
    /// C02 · a prateleira sob o quadro de ferramentas da oficina: cada ferramenta da Glass Co. aparece depois que chega.
    /// HTML: me.o.gwT6Tools e NV.t6Tools.
    /// </summary>
    public sealed class ToolBoardView : MonoBehaviour
    {
        [Tooltip("As ferramentas da prateleira.")]
        [SerializeField] private Tool[] _tools = Array.Empty<Tool>();

        public void Sync(GameState state)
        {
            foreach (var tool in _tools) tool.Model.SetActive(ToolShelf.IsAtTheWorkshop(state, tool.Id));
        }

        [Serializable]
        private struct Tool
        {
            [Tooltip("A ferramenta na loja da Glass Co. (L01 a L05).")]
            public string Id;

            public GameObject Model;
        }
    }
}
