using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.Content;
using Glasswright.Core.Counter;
using Glasswright.Core.Flow;
using Glasswright.Core.Options;
using Glasswright.Core.State;

namespace Glasswright.Core.House
{
    /// <summary>
    /// E05 · as ferramentas da Ada: o estojo dela, o que foi comprado e o que está pago e a caminho; escolher, usar ou guardar,
    /// e as lições da bancada já vistas. O que falta comprar só é contado. HTML: SCR.ferr.
    /// </summary>
    public sealed class ToolShelf
    {
        public const string LightTable = "mesa_de_luz";
        public const string LeadFilter = "filtro_de_chumbo";
        public const string AgainstTheLight = "peca_contra_a_luz";

        /// <summary>As ferramentas por linha do painel (HTML: a grade de 4 colunas e o passo das setas).</summary>
        public const int Columns = 4;

        /// <summary>O estojo da Ada (HTML: FERR, kit).</summary>
        public static readonly IReadOnlyList<string> Kit = new[] { LightTable, LeadFilter, AgainstTheLight };

        /// <summary>Todas, tidas ou não: o estojo e o gaveteiro da Glass Co. (HTML: FERR). A ordem dos textos e das figuras.</summary>
        public static readonly IReadOnlyList<string> All = Kit.Concat(GlassCounter.Tools).ToList();

        private readonly GameState _state;
        private readonly IGameContent _content;

        /// <summary>
        /// Abre a prateleira em <paramref name="toolId"/>, se ela estiver lá; senão na primeira novidade ou na mesa de luz.
        /// </summary>
        public ToolShelf(GameState state, IGameContent content, string toolId = null)
        {
            _state = state;
            _content = content;
            Selected = toolId != null && Tools.Contains(toolId) ? toolId
                : _state.NewTools.Find(t => Tools.Contains(t) && StateOf(t) == ToolShelfState.New) ?? LightTable;
        }

        /// <summary>O que aparece, na ordem: o estojo, o comprado e o que vem (HTML: tenho).</summary>
        public IReadOnlyList<string> Tools
        {
            get
            {
                var bought = GlassCounter.Tools.Where(_state.OwnedTools.Contains).ToList();
                return Kit.Concat(bought.Where(t => !IsOnTheWay(t))).Concat(bought.Where(IsOnTheWay)).ToList();
            }
        }

        public string Selected { get; private set; }

        /// <summary>As que já estão na prateleira.</summary>
        public int OwnedCount => Tools.Count(t => !IsOnTheWay(t));

        /// <summary>As que a Glass Co. ainda tem para vender (HTML: faltam).</summary>
        public int MissingCount => GlassCounter.Tools.Count(t => !_state.OwnedTools.Contains(t));

        /// <summary>A Glass Co. já atende; fechada, nada aponta para ela.</summary>
        public bool ShopOpen => GlassCoFlow.IsOpen(_state, _content);

        /// <summary>Dá para ir à Glass Co. comprar o que falta.</summary>
        public bool CanGoToTheShop => ShopOpen && MissingCount > 0;

        /// <summary>As lições da bancada para rever (HTML: cartVistos).</summary>
        public IReadOnlyList<string> Lessons => ToolCards.Order.Where(IsLessonSeen).ToList();

        /// <summary>C02 · a ferramenta comprada já chegou e fica na prateleira da oficina (HTML: t6Tools).</summary>
        public static bool IsAtTheWorkshop(GameState state, string toolId) =>
            state.OwnedTools.Contains(toolId) && !IsOnTheWay(state, toolId);

        public static bool IsFromTheKit(string toolId) => Kit.Contains(toolId);

        public ToolShelfState StateOf(string toolId) =>
            IsOnTheWay(toolId) ? ToolShelfState.OnTheWay
            : _state.NewTools.Contains(toolId) ? ToolShelfState.New : ToolShelfState.Owned;

        /// <summary>O pacote dela já está na correspondência.</summary>
        public bool IsInTheMail(string toolId) => _state.PackagesMailed.Contains(toolId);

        /// <summary>Em uso na mesa, guardada, ou null quando ela não se guarda (HTML: emUso).</summary>
        public bool? InUse(string toolId)
        {
            var option = OptionOf(toolId);
            if (option == null) return null;
            var value = OptionsFlow.Value(_state, _content, option);
            return value == null || !value.StartsWith("deslig");
        }

        /// <summary>A escolhida pode ser usada ou guardada agora.</summary>
        public bool CanToggle => InUse(Selected).HasValue && !IsOnTheWay(Selected);

        /// <summary>Escolhe uma ferramenta; a que era novidade deixa de ser (HTML: sel).</summary>
        public void Select(string toolId)
        {
            if (toolId == Selected || !Tools.Contains(toolId)) return;
            Selected = toolId;
            if (StateOf(toolId) == ToolShelfState.New) _state.NewTools.RemoveAll(t => t == toolId);
        }

        /// <summary>Anda pelo painel: uma para o lado ou uma linha (HTML: key).</summary>
        public void Move(int right, int down)
        {
            var tools = Tools;
            var i = tools.ToList().IndexOf(Selected);
            var next = i + right + down * Columns;
            if (next < 0) next = down < 0 ? i : 0;
            if (next >= tools.Count) next = tools.Count - 1;
            Select(tools[next]);
        }

        /// <summary>Usa ou guarda a escolhida: muda a opção da mesa (HTML: sw).</summary>
        public bool Toggle()
        {
            if (!CanToggle) return false;
            OptionsFlow.SetOption(_state, _content, OptionOf(Selected), InUse(Selected) == true ? OffValue(Selected) : OnValue(Selected));
            return true;
        }

        private bool IsOnTheWay(string toolId) => IsOnTheWay(_state, toolId);

        private static bool IsOnTheWay(GameState state, string toolId) =>
            state.Package.Contains(toolId) || state.PackagesMailed.Contains(toolId);

        private bool IsLessonSeen(string cardId) => _state.ToolCardsSeen.Contains(ToolCards.Get(cardId).Group);

        // HTML: OPC. Montes pela forma e pela cor dividem a mesma opção.
        private static string OptionOf(string toolId) => toolId switch
        {
            "L04" => "mesa.lupa",
            "L03" => "mesa.localizador",
            "L01" or "L02" => "mesa.bandejas",
            LightTable => "mesa.luz",
            _ => null,
        };

        private static string OnValue(string toolId) => toolId switch
        {
            "L04" => "comprada",
            "L03" => "comprado",
            LightTable => "ligada",
            _ => "compradas",
        };

        private static string OffValue(string toolId) => toolId switch
        {
            "L03" => "desligado",
            "L01" or "L02" => "desligadas",
            _ => "desligada",
        };
    }
}
