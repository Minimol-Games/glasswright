using System;
using System.Collections.Generic;
using Glasswright.Core.Content;
using Glasswright.Core.Flow;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Unity.Mathematics;

namespace Glasswright.Core.Counter
{
    /// <summary>
    /// E02 · uma visita ao balcão da Merrowby Glass Co.: escolher a folha ou a ferramenta, anotar no livro de pedidos, mexer
    /// nas linhas, tocar a sineta e sair, com o que o Sr. Hale diz. O livro fica no estado e espera a próxima visita.
    /// HTML: SCR.loja.
    /// </summary>
    public sealed class GlassCounter
    {
        /// <summary>As ferramentas do gaveteiro, na ordem dele (HTML: LOJAF).</summary>
        public static readonly IReadOnlyList<string> Tools = new[] { "L05", "L04", "L02", "L01", "L03" };

        /// <summary>O menor pedaço de folha, e o passo da quantidade, em m².</summary>
        public const double Step = 0.1;

        /// <summary>O maior pedaço de uma folha numa linha, em m².</summary>
        public const double MaxSquareMeters = 1;

        // HTML: ver_ferramenta, na ordem de Tools.
        private static readonly HaleLine[] ToolLines =
            { HaleLine.ToolCloth, HaleLine.ToolMagnifier, HaleLine.ToolShapeTrays, HaleLine.ToolColorTrays, HaleLine.ToolLocator };

        // HTML: a quantidade da bandeja quando nada falta desta cor.
        private const double DefaultSquareMeters = 0.2;

        // Folga para o erro do double ao subir para o décimo (HTML: qtyAuto).
        private const double Epsilon = 1e-6;

        private readonly GameState _state;
        private readonly IGameContent _content;
        private readonly Queue<HaleSpeech> _next = new Queue<HaleSpeech>();
        private int _looks;
        private int _shortages;

        /// <summary>Entra na loja, com a ferramenta <paramref name="toolId"/> já na bandeja quando vier uma (HTML: open).</summary>
        public GlassCounter(GameState state, IGameContent content, string toolId = null)
        {
            _state = state;
            _content = content;
            GlassFlow.Init(state, content);
            var first = state.Glass.Seen.Add("forn8");
            state.Glass.Seen.Add("forn");
            Book.RemoveAll(l => l.IsGlass ? l.Sheet < 0 || l.Sheet >= GlassSheets.Families.Count : !IsSold(l.ToolId) || state.OwnedTools.Contains(l.ToolId));

            RackIndex = GlassSheets.FirstOnRack(FirstMissingFamily());
            if (first)
            {
                Queue(HaleLine.Welcome1);
                Queue(HaleLine.Welcome2);
                Queue(HaleLine.Welcome3);
            }
            else
            {
                Queue(Book.Count > 0 ? HaleLine.BackToTheList : state.Day % 2 == 0 ? HaleLine.BackOnEvenDay : HaleLine.BackOnOddDay);
            }
            var tool = IndexOfTool(toolId);
            if (tool >= 0)
            {
                OnTools = true;
                ToolIndex = tool;
            }
            ResetQuantity();
            Speech = _next.Dequeue();
        }

        /// <summary>O livro de pedidos, ainda não pago (HTML: de.lista8).</summary>
        public List<OrderBookLine> Book => _state.OrderBook;

        public CounterLevel Level { get; private set; }

        /// <summary>A bandeja tem uma ferramenta, não uma folha (HTML: S.t).</summary>
        public bool OnTools { get; private set; }

        /// <summary>A folha escolhida, pela posição na prateleira (HTML: S.sel).</summary>
        public int RackIndex { get; private set; }

        /// <summary>A ferramenta escolhida, pela posição no gaveteiro (HTML: S.tool).</summary>
        public int ToolIndex { get; private set; }

        /// <summary>A folha escolhida, pelo índice em <see cref="GlassSheets"/>.</summary>
        public int Sheet => GlassSheets.Rack[RackIndex];

        public string Tool => Tools[ToolIndex];

        /// <summary>m² da folha na bandeja (HTML: S.qty).</summary>
        public double SquareMeters { get; private set; } = DefaultSquareMeters;

        /// <summary>A linha do livro em foco (HTML: S.li).</summary>
        public int BookLine { get; private set; }

        /// <summary>A resposta em foco na pergunta da saída é "sair sem pagar" (HTML: S.askI).</summary>
        public bool LeaveWithoutPaying { get; private set; }

        /// <summary>O recibo do pedido pago nesta visita, até a próxima linha (HTML: S.pago).</summary>
        public CounterReceipt Receipt { get; private set; }

        /// <summary>O que o Sr. Hale está dizendo.</summary>
        public HaleSpeech Speech { get; private set; }

        /// <summary>Ele ainda tem o que dizer: clicar na fala passa à próxima.</summary>
        public bool HasMoreToSay => _next.Count > 0;

        /// <summary>Quantas vezes a lata não alcançou; a tela a sacode quando muda (HTML: treme).</summary>
        public int Shakes { get; private set; }

        /// <summary>A visita acabou.</summary>
        public bool HasLeft { get; private set; }

        /// <summary>A soma do livro.</summary>
        public int Total
        {
            get
            {
                var sum = 0;
                foreach (var l in Book) sum += PriceOf(l);
                return sum;
            }
        }

        /// <summary>O preço do que está na bandeja.</summary>
        public int TrayPrice => OnTools ? _content.ToolPrice(Tool) : GlassPrice(Sheet, SquareMeters);

        /// <summary>
        /// A lata não alcança o livro, ou o livro mais a bandeja: é quando o balcão aponta para a galeria (HTML: aperto).
        /// </summary>
        public bool IsShort => Receipt == null &&
            (Total > _state.Coins || (!OnTools || StateOf(Tool) == CounterToolState.ForSale) && Total + TrayPrice > _state.Coins);

        /// <summary>
        /// Há o que mostrar em Bath: a pasta aberta, um desenho já montado e nenhuma obra de encomenda pronta na mesa
        /// (HTML: galPode).
        /// </summary>
        public bool CanPointToGallery => _state.GalleryUnlocked && GuidanceRules.BuiltDesigns(_state, _content).Count > 0 &&
            !(_state.CurrentOrder != null && _state.Built && _state.Panels == PanelsLocation.Table);

        /// <summary>A sineta fecha o pedido (HTML: bell.disabled).</summary>
        public bool CanPay => Book.Count > 0 && Receipt == null && Total <= _state.Coins;

        /// <summary>O preço de uma linha do livro (HTML: val).</summary>
        public int PriceOf(OrderBookLine line) =>
            line.IsGlass ? GlassPrice(line.Sheet, line.SquareMeters) : _content.ToolPrice(line.ToolId);

        /// <summary>Em que pé está uma ferramenta (HTML: tSt).</summary>
        public CounterToolState StateOf(string toolId)
        {
            if (_state.OwnedTools.Contains(toolId))
                return _state.Package.Contains(toolId) || _state.PackagesMailed.Contains(toolId) ? CounterToolState.InPackage : CounterToolState.Owned;
            return Book.Exists(l => l.ToolId == toolId) ? CounterToolState.InBook : CounterToolState.ForSale;
        }

        /// <summary>m² que a encomenda à espera de vidro pede desta família; 0 sem nenhuma (HTML: need).</summary>
        public double Need(string family)
        {
            var order = GuidanceRules.GlassTarget(_state);
            return order == null || _state.GlassMode != GlassMode.On ? 0 : _content.GlassNeed(order).Get(family);
        }

        /// <summary>m² desta família que ainda faltam, sem contar o livro (HTML: faltaSem).</summary>
        public double MissingBeforeBook(string family) => math.max(0, GlassRules.RoundTenth(Need(family) - Coming(family)));

        /// <summary>m² desta família que ainda faltam anotar (HTML: falta).</summary>
        public double Missing(string family) => math.max(0, GlassRules.RoundTenth(Need(family) - Coming(family) - InBook(family)));

        /// <summary>Põe na bandeja a folha desta posição da prateleira (HTML: escolhe "g").</summary>
        public void ChooseSheet(int rackIndex)
        {
            if (Level == CounterLevel.Leaving) return;
            rackIndex = math.clamp(rackIndex, 0, GlassSheets.Rack.Count - 1);
            var changed = OnTools || RackIndex != rackIndex;
            OnTools = false;
            Level = CounterLevel.Shop;
            RackIndex = rackIndex;
            ResetQuantity();
            if (!changed || HasMoreToSay) return;
            _looks++;
            // De quatro em quatro peças ele comenta o vidro.
            if (_looks % 4 == 1) Say((_looks >> 2) % 2 == 0 ? HaleLine.Glass1 : HaleLine.Glass2);
        }

        /// <summary>Põe na bandeja a ferramenta desta gaveta (HTML: escolhe "t").</summary>
        public void ChooseTool(int toolIndex)
        {
            if (Level == CounterLevel.Leaving) return;
            toolIndex = math.clamp(toolIndex, 0, Tools.Count - 1);
            var changed = !OnTools || ToolIndex != toolIndex;
            OnTools = true;
            Level = CounterLevel.Shop;
            ToolIndex = toolIndex;
            if (!changed || HasMoreToSay) return;
            _looks++;
            var state = StateOf(Tool);
            Say(state == CounterToolState.Owned ? HaleLine.ToolOwned
                : state == CounterToolState.InPackage ? HaleLine.ToolInPackage
                : ToolLines[toolIndex]);
        }

        /// <summary>Muda a quantidade da bandeja, de 0,1 a 1 m² (HTML: setQty).</summary>
        public void SetQuantity(double squareMeters)
        {
            if (Level == CounterLevel.Leaving) return;
            SquareMeters = Clamp(squareMeters);
        }

        /// <summary>
        /// Anota no livro o que está na bandeja; a ferramenta que já está nele é riscada. O recibo sai de cima do livro
        /// (HTML: add).
        /// </summary>
        public void Add()
        {
            if (Level == CounterLevel.Leaving) return;
            Receipt = null;
            if (OnTools) AddTool();
            else AddSheet();
        }

        /// <summary>Risca uma linha do livro (HTML: rm).</summary>
        public void CrossOut(int line)
        {
            if (Level == CounterLevel.Leaving || line < 0 || line >= Book.Count) return;
            Book.RemoveAt(line);
            BookLine = math.max(0, math.min(BookLine, Book.Count - 1));
            if (Book.Count == 0) Level = CounterLevel.Shop;
            SayOnly(HaleLine.CrossedOut);
        }

        /// <summary>Muda a quantidade de uma linha de vidro, um passo de cada vez (HTML: lq).</summary>
        public void ChangeLine(int line, int steps)
        {
            if (line < 0 || line >= Book.Count || !Book[line].IsGlass) return;
            var l = Book[line];
            var amount = Clamp(l.SquareMeters + steps * Step);
            if (steps > 0 && Total - PriceOf(l) + GlassPrice(l.Sheet, amount) > _state.Coins)
            {
                RunShort();
                return;
            }
            l.SquareMeters = amount;
        }

        /// <summary>Toca a sineta: paga o livro inteiro e o esvazia (HTML: pay).</summary>
        public void Pay()
        {
            if (Level == CounterLevel.Leaving || Book.Count == 0 || Receipt != null) return;
            if (Total > _state.Coins)
            {
                RunShort();
                return;
            }
            var lines = new List<GlassCoLine>();
            foreach (var l in Book)
                lines.Add(l.IsGlass ? GlassCoLine.Glass(GlassSheets.Families[l.Sheet], l.SquareMeters, l.Sheet) : GlassCoLine.Tool(l.ToolId));
            var paid = GlassCoFlow.Buy(_state, _content, lines);
            Receipt = new CounterReceipt(paid, Book.ToArray());
            Book.Clear();
            Level = CounterLevel.Shop;
            SayOnly(Receipt.HasGlass && Receipt.HasTools ? HaleLine.PaidBoth : Receipt.HasGlass ? HaleLine.PaidGlass : HaleLine.PaidTools, HaleFace.Smile);
        }

        /// <summary>A próxima fala, se houver (HTML: act "fala").</summary>
        public void Talk()
        {
            if (HasMoreToSay) Speech = _next.Dequeue();
        }

        /// <summary>Sai da loja; com linhas no livro, pergunta antes. Na pergunta, volta ao balcão (HTML: sair).</summary>
        public void Back()
        {
            if (Level == CounterLevel.Leaving) Level = CounterLevel.Shop;
            else if (Book.Count == 0) HasLeft = true;
            else
            {
                Level = CounterLevel.Leaving;
                LeaveWithoutPaying = Total > _state.Coins;
            }
        }

        /// <summary>Responde à pergunta da saída: pagar agora, ou sair e deixar o livro como está (HTML: askP, askS).</summary>
        public void Answer(bool pay)
        {
            if (Level != CounterLevel.Leaving) return;
            if (!pay)
            {
                HasLeft = true;
                return;
            }
            Level = CounterLevel.Shop;
            Pay();
        }

        /// <summary>Um comando do teclado ou do gamepad (HTML: key).</summary>
        public void Press(CounterKey key)
        {
            if (Level == CounterLevel.Leaving) PressLeaving(key);
            else if (key == CounterKey.Pay) Pay();
            else if (key == CounterKey.SwitchLevel) SwitchLevel();
            else if (Level == CounterLevel.Book) PressBook(key);
            else PressShop(key);
        }

        private void PressLeaving(CounterKey key)
        {
            switch (key)
            {
                case CounterKey.Left:
                case CounterKey.Right:
                case CounterKey.SwitchLevel:
                    // Sem xelins para pagar, só resta sair (HTML: drawAsk).
                    LeaveWithoutPaying = !LeaveWithoutPaying || Total > _state.Coins;
                    break;
                case CounterKey.Confirm:
                case CounterKey.Talk:
                    Answer(!LeaveWithoutPaying);
                    break;
                case CounterKey.Back:
                    Back();
                    break;
            }
        }

        private void PressBook(CounterKey key)
        {
            switch (key)
            {
                case CounterKey.Down:
                    BookLine = math.min(Book.Count - 1, BookLine + 1);
                    break;
                case CounterKey.Up:
                    BookLine = math.max(0, BookLine - 1);
                    break;
                case CounterKey.Left:
                case CounterKey.Less:
                    ChangeLine(BookLine, -1);
                    break;
                case CounterKey.Right:
                case CounterKey.More:
                    ChangeLine(BookLine, 1);
                    break;
                case CounterKey.CrossOut:
                    CrossOut(BookLine);
                    break;
                case CounterKey.Confirm:
                    Pay();
                    break;
                case CounterKey.Back:
                    Level = CounterLevel.Shop;
                    break;
            }
        }

        private void PressShop(CounterKey key)
        {
            switch (key)
            {
                case CounterKey.Back:
                    Back();
                    break;
                case CounterKey.Confirm:
                    Add();
                    break;
                case CounterKey.Talk:
                    Talk();
                    break;
                case CounterKey.More:
                case CounterKey.Up when !OnTools:
                    if (!OnTools) SetQuantity(SquareMeters + Step);
                    break;
                case CounterKey.Less:
                case CounterKey.Down when !OnTools:
                    if (!OnTools) SetQuantity(SquareMeters - Step);
                    break;
                case CounterKey.Up:
                    ChooseTool(ToolIndex - 1);
                    break;
                case CounterKey.Down:
                    ChooseTool(ToolIndex + 1);
                    break;
                case CounterKey.Right when !OnTools:
                    // Depois da última folha vem o gaveteiro.
                    if (RackIndex >= GlassSheets.Rack.Count - 1) ChooseTool(0);
                    else ChooseSheet(RackIndex + 1);
                    break;
                case CounterKey.Left:
                    ChooseSheet(OnTools ? GlassSheets.Rack.Count - 1 : RackIndex - 1);
                    break;
            }
        }

        private void SwitchLevel()
        {
            if (Book.Count == 0 || Receipt != null) return;
            Level = Level == CounterLevel.Book ? CounterLevel.Shop : CounterLevel.Book;
            BookLine = math.min(BookLine, Book.Count - 1);
        }

        private void AddSheet()
        {
            if (Total + TrayPrice > _state.Coins)
            {
                RunShort();
                return;
            }
            var wasCovered = IsOrderCovered();
            var line = Book.Find(l => l.IsGlass && l.Sheet == Sheet);
            if (line == null) Book.Add(line = new OrderBookLine { Sheet = Sheet, SquareMeters = SquareMeters });
            else line.SquareMeters = math.min(MaxSquareMeters, GlassRules.RoundTenth(line.SquareMeters + SquareMeters));

            _next.Clear();
            if (!wasCovered && IsOrderCovered()) Queue(HaleLine.OrderCovered);
            Speech = new HaleSpeech(HaleLine.NotedGlass, HaleFace.Smile, line.Sheet, line.SquareMeters);
            ResetQuantity();
        }

        private void AddTool()
        {
            var state = StateOf(Tool);
            if (state == CounterToolState.Owned || state == CounterToolState.InPackage)
            {
                SayOnly(state == CounterToolState.Owned ? HaleLine.ToolOwned : HaleLine.ToolInPackage);
                return;
            }
            if (state == CounterToolState.InBook)
            {
                Book.RemoveAll(l => l.ToolId == Tool);
                SayOnly(HaleLine.CrossedOut);
                return;
            }
            if (Total + TrayPrice > _state.Coins)
            {
                RunShort();
                return;
            }
            Book.Add(new OrderBookLine { ToolId = Tool });
            _next.Clear();
            Speech = new HaleSpeech(HaleLine.NotedTool, HaleFace.Smile, toolId: Tool);
        }

        // HTML: semX.
        private void RunShort()
        {
            Shakes++;
            if (!CanPointToGallery)
            {
                SayOnly(HaleLine.Short, HaleFace.Worried);
                return;
            }
            _shortages++;
            SayOnly(_shortages % 2 == 0 ? HaleLine.ShortTryGallery1 : HaleLine.ShortTryGallery2, HaleFace.Worried);
        }

        // HTML: qtyAuto, o que falta desta cor, subindo ao décimo.
        private void ResetQuantity()
        {
            var missing = Missing(GlassSheets.Families[Sheet]);
            SquareMeters = math.clamp(missing > 0 ? math.ceil(missing * 10 - Epsilon) / 10 : DefaultSquareMeters, Step, MaxSquareMeters);
        }

        // HTML: coberta.
        private bool IsOrderCovered()
        {
            var asks = false;
            foreach (var f in GlassSheets.RackFamilies)
            {
                if (Need(f) <= 0) continue;
                asks = true;
                if (Missing(f) > 0) return false;
            }
            return asks;
        }

        // HTML: open f0, a primeira cor que falta à encomenda e não está a caminho.
        private string FirstMissingFamily()
        {
            var order = GuidanceRules.GlassTarget(_state);
            if (order != null)
            {
                var missing = GlassFlow.Shortfall(_state, _content, order);
                foreach (var f in GlassSheets.RackFamilies)
                    if (missing.Get(f) - Pending(f) > 0) return f;
            }
            return GlassSheets.RackFamilies[0];
        }

        private double Coming(string family) => _state.Glass.Stock.Get(family) + Pending(family);

        // HTML: pend.
        private double Pending(string family) =>
            GlassRules.RoundTenth((_state.Glass.Ordered?.Get(family) ?? 0) + (_state.Glass.Cargo?.Get(family) ?? 0));

        private double InBook(string family)
        {
            double sum = 0;
            foreach (var l in Book)
                if (l.IsGlass && GlassSheets.Families[l.Sheet] == family) sum += l.SquareMeters;
            return sum;
        }

        private int GlassPrice(int sheet, double squareMeters) =>
            GlassCoFlow.LinePrice(_content, GlassCoLine.Glass(GlassSheets.Families[sheet], squareMeters));

        private static double Clamp(double squareMeters) =>
            math.clamp(GlassRules.RoundTenth(squareMeters), Step, MaxSquareMeters);

        private static bool IsSold(string toolId) => IndexOfTool(toolId) >= 0;

        private static int IndexOfTool(string toolId)
        {
            for (var i = 0; i < Tools.Count; i++)
                if (Tools[i] == toolId) return i;
            return -1;
        }

        private void Queue(HaleLine line) => _next.Enqueue(new HaleSpeech(line));

        private void Say(HaleLine line, HaleFace face = HaleFace.Neutral) => Speech = new HaleSpeech(line, face);

        // A fala que corta as que estavam por vir (HTML: S.falas = []).
        private void SayOnly(HaleLine line, HaleFace face = HaleFace.Neutral)
        {
            _next.Clear();
            Say(line, face);
        }
    }
}
