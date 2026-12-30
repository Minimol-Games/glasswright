using System;
using System.Collections.Generic;
using Glasswright.Core.Flow;
using Glasswright.Framework.Input;
using Glasswright.Framework.Reading;
using Glasswright.UI.Paper;
using UnityEngine;
using UnityEngine.Localization;

namespace Glasswright.App.House
{
    // E13, B14 · a Gazeta de Merrowby: na manhã seguinte à entrega que rendeu um título, o jornal toma a tela, e o recorte vai
    // para o caderno (HTML: NV.tituloMomento, GW94.gazeta e GW94.recortesHtml).
    public sealed partial class HouseBootstrap
    {
        // Textos por notícia: a linha de cima, a manchete, a abertura e a fala.
        private const int StoryTexts = 4;

        // HTML: .slice(-4).
        private const int CuttingsShown = 4;

        [Header("Gazeta (E13)")]
        [SerializeField] private GazetteView _gazetteView;

        [Tooltip("Os textos, na ordem do GazetteText.")]
        [SerializeField] private LocalizedString[] _gazetteTexts = new LocalizedString[0];

        [Tooltip("Quatro por notícia (linha de cima, manchete, abertura, fala): do 2º ao 5º título, e a dos outros (HTML: GW94GZ.T).")]
        [SerializeField] private LocalizedString[] _gazetteStories = new LocalizedString[0];

        [Tooltip("As notas do rodapé (HTML: GW94GZ.notas).")]
        [SerializeField] private LocalizedString[] _gazetteNotes = new LocalizedString[0];

        [Tooltip("Segundos que o jornal espera a casa ficar livre; depois disso, fica para a manhã seguinte (HTML: 800 × 200 ms).")]
        [SerializeField] private float _gazettePatience = 160;

        /// <summary>A tela da Gazeta (para os testes).</summary>
        internal GazetteView GazetteScreen => _gazetteView;

        /// <summary>
        /// Mostra a Gazeta que espera, quando a casa estiver livre; <paramref name="then"/> vem depois do recorte, ou logo, se
        /// não há jornal.
        /// </summary>
        internal async void ShowGazette(Action then)
        {
            if (_gazetteView == null || GazetteFlow.Pending(State, _content) == null)
            {
                then?.Invoke();
                return;
            }
            var until = Time.unscaledTime + _gazettePatience;
            try
            {
                while (!HouseIsFree())
                {
                    if (Time.unscaledTime > until) return;
                    await Awaitable.NextFrameAsync(destroyCancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (_gazetteView.Shown || !(GazetteFlow.Pending(State, _content) is { } issue)) return;
            var now = Time.realtimeSinceStartupAsDouble;
            Reading.Close(now);
            var layer = Owner.Open(InputLayer.Takeover);
            SetHudVisible(false);
            _gazetteView.Show(GazetteContent(issue), Reading.LastVia == InputVia.Gamepad, () => KeepCutting(issue, layer, then));
        }

        private bool HouseIsFree() => Owner.Top == null && Navigation.Screen == null && _house.Zoomed == null
            && (Reading.Active == null || Reading.Active.Kind == ReadingKind.Caption && !Reading.Active.Modal);

        private async void KeepCutting(GazetteIssue issue, IDisposable layer, Action then)
        {
            GazetteFlow.Keep(State, issue);
            _gazetteView.Close();
            SetHudVisible(true);
            try
            {
                // A camada sai no quadro seguinte, para a tecla do botão não chegar à casa.
                await Awaitable.NextFrameAsync(destroyCancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            layer.Dispose();
            var body = new LocalizedString(_plainText.TableReference, _plainText.TableEntryReference)
            {
                Arguments = new object[] { Gazette(GazetteText.Kept) },
            };
            Reading.Open(new ReadingText { Kind = ReadingKind.Caption, Modal = false, Body = body, OnAdvance = then },
                Time.realtimeSinceStartupAsDouble);
        }

        // HTML: GW94.gzHtml. O jogo trata quem joga no feminino (GWg).
        private GazettePage GazetteContent(GazetteIssue issue)
        {
            var id = issue.OrderId;
            var title = Text(_titleNames[issue.TitleIndex]);
            var story = StoryOf(issue.TitleIndex);
            var page = new GazettePage
            {
                Extra = Gazette(GazetteText.Extra),
                Name = Gazette(GazetteText.Name),
                Motto = Gazette(GazetteText.Motto),
                Town = Gazette(GazetteText.Town),
                Date = LongDate(State.Day),
                Price = Gazette(GazetteText.Price),
                Kicker = At(_gazetteStories, story),
                Headline = At(_gazetteStories, story + 1),
                Quote = At(_gazetteStories, story + 3),
                TitleHeading = Gazette(GazetteText.NameInTown),
                TitleName = title,
                Notes = Array.ConvertAll(_gazetteNotes, Text),
                Button = Gazette(GazetteText.Keep),
            };
            if (id == null) return page;
            var inTown = _content.IsCityOrder(id);
            var place = PlaceOf(id);
            page.Opening = At(_gazetteStories, story + 2, "\u201C" + OrderTitle(id) + "\u201D",
                Gazette(inTown ? GazetteText.Fitted : GazetteText.Sent),
                Gazette(inTown ? GazetteText.AtThePlace : GazetteText.ToThePlace, inTown && Language != "en" || place.StartsWith("The ", StringComparison.Ordinal) ? LowerFirst(place) : place),
                title.ToLowerInvariant());
            var glass = OrderGlass(id);
            page.Engraving = WindowPicture(id);
            page.EngravingSize = new Vector2((float)glass.Width, (float)glass.Height);
            page.EngravingCaption = Gazette(GazetteText.Engraving, OrderTitle(id), FamilyInASentence(OrderClient(id)));
            return page;
        }

        // Só o texto do 2º ao 5º título é próprio.
        private int StoryOf(int titleIndex)
        {
            var last = _gazetteStories.Length / StoryTexts - 1;
            return (titleIndex >= 1 && titleIndex <= last ? titleIndex - 1 : last) * StoryTexts;
        }

        // HTML: replace(/^Família /, "a família "); aqui o artigo também desce em inglês e espanhol.
        private static string FamilyInASentence(string client)
        {
            if (client.StartsWith("Família ", StringComparison.Ordinal)) return "a " + LowerFirst(client);
            return client.StartsWith("The ", StringComparison.Ordinal) || client.StartsWith("La ", StringComparison.Ordinal)
                || client.StartsWith("Los ", StringComparison.Ordinal) ? LowerFirst(client) : client;
        }

        private static string LowerFirst(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToLowerInvariant(text[0]) + text.Substring(1);

        // A aba Ofício do caderno: os últimos recortes (HTML: GW94.recortesHtml).
        private void AddCuttings(NotebookCraft page)
        {
            var cuttings = State.GazetteCuttings;
            if (cuttings.Count == 0) return;
            page.CuttingsHeading = Gazette(GazetteText.Cuttings);
            page.GazetteName = Gazette(GazetteText.Name);
            for (var i = Math.Max(0, cuttings.Count - CuttingsShown); i < cuttings.Count; i++)
                page.Cuttings.Add(new KeyValuePair<string, string>(At(_gazetteStories, StoryOf(cuttings[i].TitleIndex) + 1),
                    ShortDate(cuttings[i].Day)));
        }

        private string Gazette(GazetteText text, params object[] args) => At(_gazetteTexts, (int)text, args);
    }
}
