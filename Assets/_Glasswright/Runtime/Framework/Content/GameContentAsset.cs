using System;
using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Economy;
using Glasswright.Core.Glass;
using Glasswright.Core.Options;
using Glasswright.Core.Windows;
using UnityEngine;

namespace Glasswright.Framework.Content
{
    /// <summary>
    /// O conteúdo do jogo (encomendas, agenda, títulos, opções, preços, discos, ferramentas e peças por mesa), gerado dos
    /// dados extraídos do HTML (Data/Html) pelo importador do Editor (menu Glasswright ▸ Data ▸ Import Game Content).
    /// É o <see cref="IGameContent"/> que o jogo entrega aos serviços do Core. Não editar à mão: mudar o extrator e
    /// importar de novo.
    /// </summary>
    [CreateAssetMenu(menuName = "Glasswright/Game Content", fileName = "GameContent")]
    public sealed class GameContentAsset : ScriptableObject, IGameContent
    {
        [SerializeField] private string[] _orderSequence = new string[0];
        [SerializeField] private OrderContentData[] _orders = new OrderContentData[0];
        [SerializeField] private int[] _titleThresholds = new int[0];
        [SerializeField] private AgendaBeatData[] _agenda = new AgendaBeatData[0];
        [SerializeField] private OptionDefinitionData[] _options = new OptionDefinitionData[0];
        [SerializeField] private FamilyAmountData[] _familyPrices = new FamilyAmountData[0];
        [SerializeField] private StainedGlassSplitData[] _gallerySplits = new StainedGlassSplitData[0];
        [SerializeField] private string[] _stainedGlass = new string[0];
        [SerializeField] private WindowShapeData[] _windowShapes = new WindowShapeData[0];
        [SerializeField] private RecordContentData[] _records = new RecordContentData[0];
        [SerializeField] private ToolPriceData[] _tools = new ToolPriceData[0];
        [SerializeField] private PieceCountData[] _pieces = new PieceCountData[0];

        private Dictionary<string, OrderContentData> _orderIndex;
        private List<AgendaBeat> _agendaCache;
        private List<GameOptionDefinition> _optionsCache;
        private Dictionary<string, int> _pricesCache;
        private Dictionary<string, int> _piecesIndex;

        public IReadOnlyList<string> OrderSequence => _orderSequence;

        public IReadOnlyList<int> TitleThresholds => _titleThresholds;

        public IReadOnlyList<AgendaBeat> Agenda =>
            _agendaCache ??= _agenda.Select(b => new AgendaBeat(b.Type, string.IsNullOrEmpty(b.OrderId) ? null : b.OrderId, b.Skip)).ToList();

        public IReadOnlyList<GameOptionDefinition> Options =>
            _optionsCache ??= _options.Select(o => new GameOptionDefinition(o.Id, o.Values, o.Scope,
                o.Presets.ToDictionary(p => p.Style, p => p.Value),
                o.Tables.ToDictionary(t => t.Level, t => t.Value))).ToList();

        public IReadOnlyDictionary<string, int> FamilyPrices =>
            _pricesCache ??= _familyPrices.ToDictionary(p => p.Family, p => (int)p.Value);

        public bool IsCityOrder(string orderId) => Order(orderId).City;

        public OrderTerms Terms(string orderId)
        {
            var o = Order(orderId);
            return new OrderTerms(o.LetterCoins, o.Level, o.DirtySheets, o.PartialPercent);
        }

        public int PrestigeReward(string orderId) => Order(orderId).Prestige;

        public string Cut(string orderId) => Order(orderId).Cut;

        public int NominalSize(string orderId) => Order(orderId).NominalSize;

        public int CardPieces(string orderId) => Order(orderId).CardPieces;

        public GlassAmounts GlassNeed(string orderId) => Amounts(Order(orderId).GlassNeed);

        public string OrderStainedGlass(string orderId) => Order(orderId).StainedGlass;

        public string OrderRoom(string orderId)
        {
            var room = Order(orderId).Room;
            return string.IsNullOrEmpty(room) ? null : room;
        }

        public int PieceCount(string stainedGlass, string cut, int size, string scale)
        {
            _piecesIndex ??= _pieces.ToDictionary(p => PieceKey(p.StainedGlass, p.Cut, p.Size, p.Scale), p => p.Pieces);
            if (_piecesIndex.TryGetValue(PieceKey(stainedGlass, cut, size, scale), out var pieces)) return pieces;
            throw new KeyNotFoundException($"Peças de {stainedGlass}|{cut}|{size}|{scale} fora do conteúdo.");
        }

        public GlassAmounts GallerySplit(string stainedGlass)
        {
            foreach (var s in _gallerySplits)
                if (string.Equals(s.StainedGlass, stainedGlass, StringComparison.OrdinalIgnoreCase))
                    return Amounts(s.Split);
            return null;
        }

        public bool HasStainedGlass(string stainedGlass) => Array.IndexOf(_stainedGlass, stainedGlass) >= 0;

        public WindowShape StainedGlassShape(string stainedGlass)
        {
            foreach (var w in _windowShapes)
                if (w.StainedGlass == stainedGlass) return new WindowShape(w.Width, w.Height, w.Shape, w.SpringY);
            throw new KeyNotFoundException($"Vitral {stainedGlass} fora do conteúdo.");
        }

        public int ToolPrice(string toolId)
        {
            foreach (var t in _tools)
                if (t.Id == toolId) return t.Price;
            return 0;
        }

        public IReadOnlyList<string> Records => Array.ConvertAll(_records, r => r.Id);

        public bool RecordForSale(string recordId) => Array.Exists(_records, r => r.Id == recordId && r.ForSale);

        public int RecordPrice(string recordId)
        {
            foreach (var r in _records)
                if (r.Id == recordId) return r.Price;
            throw new KeyNotFoundException($"Disco {recordId} fora do conteúdo.");
        }

        /// <summary>Troca o conteúdo (só o importador do Editor chama).</summary>
        public void Replace(string[] orderSequence, OrderContentData[] orders, int[] titleThresholds,
            AgendaBeatData[] agenda, OptionDefinitionData[] options, FamilyAmountData[] familyPrices,
            StainedGlassSplitData[] gallerySplits, string[] stainedGlass, WindowShapeData[] windowShapes,
            RecordContentData[] records,
            ToolPriceData[] tools, PieceCountData[] pieces)
        {
            _orderSequence = orderSequence;
            _orders = orders;
            _titleThresholds = titleThresholds;
            _agenda = agenda;
            _options = options;
            _familyPrices = familyPrices;
            _gallerySplits = gallerySplits;
            _stainedGlass = stainedGlass;
            _windowShapes = windowShapes;
            _records = records;
            _tools = tools;
            _pieces = pieces;
            _orderIndex = null;
            _agendaCache = null;
            _optionsCache = null;
            _pricesCache = null;
            _piecesIndex = null;
        }

        private OrderContentData Order(string orderId)
        {
            _orderIndex ??= _orders.ToDictionary(o => o.Id);
            if (_orderIndex.TryGetValue(orderId, out var order)) return order;
            throw new KeyNotFoundException($"Encomenda {orderId} fora do conteúdo.");
        }

        private static GlassAmounts Amounts(FamilyAmountData[] data)
        {
            var amounts = new GlassAmounts();
            foreach (var a in data) amounts.Set(a.Family, a.Value);
            return amounts;
        }

        private static string PieceKey(string stainedGlass, string cut, int size, string scale) =>
            stainedGlass + "|" + cut + "|" + size + "|" + scale;
    }
}
