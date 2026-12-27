using System;
using System.Collections.Generic;
using System.Globalization;
using Glasswright.Core.Bench.Tools;
using Glasswright.Core.House;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.UI.Bench;
using Glasswright.UI.Paper;
using Glasswright.Core.Options;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // E05 · as ferramentas da Ada: abrem pela prateleira da loja e pelo quadro da oficina. A regra é do ToolShelf; aqui só se
    // montam os textos. As lições abrem o cartão da ferramenta por cima (HTML: SCR.ferr e SCR.cartao com rever).
    public sealed partial class HouseBootstrap
    {
        // As estações que abrem a tela: a prateleira da loja e o quadro da oficina (HTML: to "T08").
        private const string ToolShelfStation = "prat";
        private const string ToolBoardStation = "quadro";

        [Header("Ferramentas da Ada (E05)")]
        [SerializeField] private ToolShelfView _toolsView;

        [Tooltip("O cartão de uma lição da bancada, para rever.")]
        [SerializeField] private ToolCardView _lessonCard;

        [Tooltip("Os textos, na ordem do ToolShelfText.")]
        [SerializeField] private LocalizedString[] _toolsTexts = new LocalizedString[0];

        [Tooltip("O estojo da Ada, na ordem do ToolShelf.Kit. As da Glass Co. usam os textos do gaveteiro (E02).")]
        [SerializeField] private LocalizedString[] _kitNames = new LocalizedString[0];

        [SerializeField] private LocalizedString[] _kitDoes = new LocalizedString[0];

        [SerializeField] private LocalizedString[] _kitWheres = new LocalizedString[0];

        [Tooltip("O bilhete da Ada de cada ferramenta, na ordem do ToolShelf.All.")]
        [SerializeField] private LocalizedString[] _toolNotes = new LocalizedString[0];

        [Tooltip("O que a figura de cada uma diz, na mesma ordem, separado por \"|\".")]
        [SerializeField] private LocalizedString[] _toolDemos = new LocalizedString[0];

        [Tooltip("O que a demonstração diz em cada passo, na mesma ordem, separado por \"|\"; vazio quando é sempre o mesmo.")]
        [SerializeField] private LocalizedString[] _toolDemoSteps = new LocalizedString[0];

        [Tooltip("O nome de cada lição, na ordem do ToolCards.Order.")]
        [SerializeField] private LocalizedString[] _lessonNames = new LocalizedString[0];

        private ToolShelf _tools;
        private IDisposable _toolsLayer;
        private string _lesson;
        private double _lessonOpenedAt;

        /// <summary>A tela das ferramentas (para os testes).</summary>
        internal ToolShelfView ToolsScreen => _toolsView;

        /// <summary>O cartão da lição (para os testes).</summary>
        internal ToolCardView LessonCard => _lessonCard;

        private bool OpensTheTools(string station) =>
            Navigation.Current == RoomIds.Shop && station == ToolShelfStation
            || Navigation.Current == RoomIds.Workshop && station == ToolBoardStation;

        /// <summary>Abre as ferramentas da Ada (HTML: NV.openShop).</summary>
        internal void OpenTools(string toolId = null)
        {
            if (_toolsView == null || _toolsView.Shown || Owner == null) return;
            _tools = new ToolShelf(State, _content, toolId);
            _toolsLayer ??= Owner.Open(InputLayer.Paper);
            _toolsView.Show(ToolsContent(), Reading.LastVia == InputVia.Gamepad, new ToolShelfActions
            {
                Select = id => AtTheToolShelf(t => t.Select(id)),
                Move = (right, down) => AtTheToolShelf(t => t.Move(right, down)),
                Toggle = () => AtTheToolShelf(t => t.Toggle()),
                Shop = () => LeaveTools(() => GoToTheMap(TownMap.GlassCo)),
                Lesson = OpenLesson,
                Leave = () => LeaveTools(null),
            });
        }

        private void AtTheToolShelf(Action<ToolShelf> act)
        {
            if (_tools == null) return;
            act(_tools);
            _toolsView.Refresh(ToolsContent());
        }

        // A camada sai no quadro seguinte, para a tecla que fechou a tela não chegar à casa.
        private async void LeaveTools(Action then)
        {
            if (_tools == null) return;
            _tools = null;
            _toolsView.Close();
            then?.Invoke();
            try
            {
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
            if (_toolsView != null && _toolsView.Shown) return;
            _toolsLayer?.Dispose();
            _toolsLayer = null;
        }

        // ---------- as lições ----------

        // O cartão toma o lugar da prateleira; a camada do papel continua aberta (HTML: open("cartao", { rever })).
        private async void OpenLesson(string cardId)
        {
            var card = ToolCards.Get(cardId);
            if (_tools == null || card == null || _lessonCard == null) return;
            _tools = null;
            _toolsView.Close();
            _lesson = cardId;
            var openedAt = _lessonOpenedAt = Time.unscaledTimeAsDouble;
            _lessonCard.Confirmed += CloseLesson;
            ShowShortcuts(_lessonCard.gameObject);
            _lessonCard.ReducedMotion = ReducedMotion;
            _lessonCard.ShowLesson(card);
            try
            {
                while (Time.unscaledTimeAsDouble - openedAt < ToolCardQueue.ButtonAfter)
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (_lesson == cardId && _lessonOpenedAt == openedAt) _lessonCard.SetReady(true);
        }

        private void CloseLesson()
        {
            if (_lesson == null || Time.unscaledTimeAsDouble - _lessonOpenedAt <= ToolCardQueue.ConfirmAfter) return;
            _lesson = null;
            _lessonCard.Confirmed -= CloseLesson;
            _lessonCard.Show(null);
            OpenTools();
        }

        // ---------- os textos ----------

        private ToolShelfPage ToolsContent()
        {
            var id = _tools.Selected;
            var index = ToolIndex(id);
            var coming = _tools.StateOf(id) == ToolShelfState.OnTheWay;
            var missing = _tools.MissingCount;
            var page = new ToolShelfPage
            {
                Close = Tool(ToolShelfText.Close),
                Title = Tool(ToolShelfText.Title),
                Subtitle = Tool(ToolShelfText.Subtitle),
                Coins = State.Coins.ToString(CultureInfo.InvariantCulture),
                CoinsUnit = CoinsUnit(State.Coins),
                InTheTin = Shop(GlassCoText.InTheTin),
                Count = Tool(ToolShelfText.Count, _tools.OwnedCount),
                LessonsHeading = Tool(ToolShelfText.LessonsHeading),
                Picture = index,
                PictureLabel = Tool(ToolShelfText.PictureLabel),
                PictureCaptions = At(_toolDemos, index).Split('|'),
                Demo = ToolDemo.OfTool(id),
                DemoCaptions = index < _toolDemoSteps.Length && !_toolDemoSteps[index].IsEmpty
                    ? At(_toolDemoSteps, index).Split('|') : new string[0],
                ReducedMotion = ReducedMotion,
                Name = ToolName(index),
                Does = ToolText(_kitDoes, _drawerDoes, index),
                WhereHeading = Tool(ToolShelfText.WhereHeading),
                Where = ToolText(_kitWheres, _drawerWheres, index),
                CallHeading = Tool(ToolShelfText.CallHeading),
                SourceHeading = Tool(ToolShelfText.SourceHeading),
                Source = ToolSource(id),
                AdaNote = Tool(ToolShelfText.AdaNote, At(_toolNotes, index)),
                FootNote = !_tools.CanGoToTheShop ? null
                    : Tool(missing == 1 ? ToolShelfText.FootOne : ToolShelfText.FootMany, missing),
            };
            AddToolCall(page, id);
            if (coming)
            {
                page.ComingHeading = Tool(ToolShelfText.ComingHeading);
                page.Coming = _tools.IsInTheMail(id) ? Tool(ToolShelfText.ComingInTheMail) : OnMonday(Tool(ToolShelfText.ComingTomorrow));
            }
            else if (_tools.InUse(id) is { } inUse)
            {
                page.InUse = inUse;
                page.Switch = Tool(inUse ? ToolShelfText.InUse : ToolShelfText.PutAway);
                page.SwitchHelp = Tool(ToolShelfText.SwitchHelp);
            }
            foreach (var tool in _tools.Tools) page.Tools.Add(ToolItem(tool));
            foreach (var lesson in _tools.Lessons)
                page.Lessons.Add(new KeyValuePair<string, string>(lesson, At(_lessonNames, IndexOf(ToolCards.Order, lesson))));
            if (_tools.ShopOpen)
            {
                page.InviteHeading = Tool(ToolShelfText.InviteHeading);
                page.InviteName = Tool(ToolShelfText.InviteName);
                page.InviteText = missing == 0 ? Tool(ToolShelfText.InviteNone)
                    : Tool(missing == 1 ? ToolShelfText.InviteOne : ToolShelfText.InviteMany, missing);
                page.InviteButton = missing > 0 ? Tool(ToolShelfText.InviteButton) : null;
            }
            void Hint(ToolShelfText text, string key) => page.Hints.Add(new KeyValuePair<string[], string>(new[] { key }, Tool(text)));
            Hint(ToolShelfText.HintTool, "\u2190\u2191\u2193\u2192");
            if (_tools.CanToggle) Hint(ToolShelfText.HintToggle, "A");
            if (_tools.CanGoToTheShop) Hint(ToolShelfText.HintShop, "g");
            Hint(ToolShelfText.HintBack, "B");
            return page;
        }

        private ToolShelfItem ToolItem(string id)
        {
            var state = _tools.StateOf(id);
            var item = new ToolShelfItem
            {
                Id = id,
                Index = ToolIndex(id),
                Name = ToolName(ToolIndex(id)),
                Source = state == ToolShelfState.OnTheWay ? Tool(ToolShelfText.Paid) : ToolSource(id),
                State = state,
                Selected = id == _tools.Selected,
                Stamp = state == ToolShelfState.New ? Tool(ToolShelfText.New) : null,
            };
            if (state == ToolShelfState.OnTheWay)
                item.Tag = _tools.IsInTheMail(id) ? Tool(ToolShelfText.TagArrived) : OnMonday(Tool(ToolShelfText.TagTomorrow));
            return item;
        }

        // HTML: t.tecla, com "—" no pano e "Op" na mesa de luz.
        private void AddToolCall(ToolShelfPage page, string id)
        {
            page.CallKey = id switch
            {
                "L04" => KeyOf(Shortcuts.Magnifier),
                "L03" => KeyOf(Shortcuts.Locator),
                "L01" or "L02" => KeyOf(Shortcuts.Piles),
                ToolShelf.LeadFilter => KeyOf(Shortcuts.Lead),
                ToolShelf.AgainstTheLight => KeyNames.Of(Shortcuts.Keys(State, Shortcuts.CloseUp)[0], Tool(ToolShelfText.CallSpace)),
                _ => null,
            };
            page.Call = Tool(page.CallKey != null ? ToolShelfText.CallKey
                : id == ToolShelf.LightTable ? ToolShelfText.CallHere : ToolShelfText.CallAlways);
            if (id == ToolShelf.AgainstTheLight) page.CallAfter = Tool(ToolShelfText.CallHold);
        }

        private string KeyOf(string shortcut) => KeyName(Shortcuts.Keys(State, shortcut)[0]);

        private string ToolSource(string id) => Tool(ToolShelf.IsFromTheKit(id) ? ToolShelfText.Kit : ToolShelfText.Bought);

        private string ToolName(int index) => ToolText(_kitNames, _drawerNames, index);

        // O estojo vem antes do gaveteiro no ToolShelf.All.
        private static string ToolText(LocalizedString[] kit, LocalizedString[] drawers, int index) =>
            index < ToolShelf.Kit.Count ? At(kit, index) : At(drawers, index - ToolShelf.Kit.Count);

        private static int ToolIndex(string id) => IndexOf(ToolShelf.All, id);

        private static int IndexOf(IReadOnlyList<string> list, string id)
        {
            for (var i = 0; i < list.Count; i++)
                if (list[i] == id) return i;
            return -1;
        }

        private string Tool(ToolShelfText text) => At(_toolsTexts, (int)text);

        private string Tool(ToolShelfText text, params object[] args) => At(_toolsTexts, (int)text, args);
    }
}
