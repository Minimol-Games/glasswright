using System.Collections.Generic;
using System.IO;
using System.Linq;
using Glasswright.Core.Content;
using Glasswright.Core.Glass;
using Glasswright.Core.Options;
using Glasswright.Core.Windows;
using Glasswright.Framework.Content;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Glasswright.Editor.Data
{
    /// <summary>
    /// B04 · importa o conteúdo do jogo extraído do HTML (Data/Html: house, orders, catalog, options, glassco e
    /// windows) para o <see cref="GameContentAsset"/>. As peças por mesa (bancada z1) vêm dos valores dourados
    /// (Tests/Golden/pieces.json), que o extrator tira do jogo rodando. Repetível: importar de novo regrava o mesmo
    /// asset (CONVENCOES §9).
    /// </summary>
    public static class GameContentImporter
    {
        public const string DataDir = "Assets/_Glasswright/Data/Html";
        public const string PiecesPath = "Assets/_Glasswright/Tests/Golden/pieces.json";
        public const string AssetPath = "Assets/_Glasswright/Data/GameContent.asset";

        [MenuItem("Glasswright/Data/Import Game Content")]
        public static void Import()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameContentAsset>(AssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<GameContentAsset>();
                AssetDatabase.CreateAsset(asset, AssetPath);
            }
            Fill(asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Um asset novo, só em memória, com o conteúdo dos dados (para os testes).</summary>
        public static GameContentAsset Build()
        {
            var asset = ScriptableObject.CreateInstance<GameContentAsset>();
            Fill(asset);
            return asset;
        }

        private static WindowShapeData Shape(string id, JObject v)
        {
            var s = WindowShape.FromSilhouette((int)v["W"]!, (int)v["H"]!, (string)v["forma"],
                v["silhueta"]!.Select(p => ((double)p[0]!, (double)p[1]!)));
            return new WindowShapeData { StainedGlass = id, Width = s.Width, Height = s.Height, Shape = s.Shape, SpringY = s.SpringY };
        }

        private static void Fill(GameContentAsset asset)
        {
            var house = Load("pt-BR/house.json");
            var orders = Load("pt-BR/orders.json");
            var windows = Load("common/windows.json");
            var city = new HashSet<string>(((JObject)house["cidade"]!).Properties().Select(p => p.Name));
            var splits = (JObject)house["VIDSPLIT"]!;

            var orderData = orders.Properties().Select(p =>
            {
                var o = (JObject)p.Value;
                var glass = ((string)o["vitral"])!.ToUpperInvariant();
                var w = windows[glass]!;
                var split = splits[p.Name];
                var need = GlassRules.Need(GlassRules.WindowArea((int)w["W"]!, (int)w["H"]!),
                    split == null ? null : Amounts(split));
                return new OrderContentData
                {
                    Id = p.Name, City = city.Contains(p.Name), LetterCoins = (int)o["moedas"]!, Level = (int)o["nivel"]!,
                    DirtySheets = (int)o["sujas"]!, PartialPercent = (int)o["parcial"]!, Prestige = (int)o["prestigio"]!,
                    Cut = (string)o["corte"], NominalSize = (int)o["tamanho"]!, StainedGlass = glass,
                    CardPieces = (int?)w["v10"]?["alvo"] is int t && t > 0 ? t : (int)o["tamanho"]!,
                    Room = (string)o["comodo"] ?? "", GlassNeed = Data(need),
                };
            }).ToArray();

            var gallerySplits = new List<StainedGlassSplitData>();
            foreach (var p in splits.Properties())
            {
                var glass = ((string)orders[p.Name]?["vitral"])?.ToUpperInvariant();
                if (glass == null || gallerySplits.Any(s => s.StainedGlass == glass)) continue;
                gallerySplits.Add(new StainedGlassSplitData { StainedGlass = glass, Split = Data(Amounts(p.Value)) });
            }

            asset.Replace(
                house["ordem"]!.Select(t => (string)t).ToArray(),
                orderData,
                Load("pt-BR/catalog.json")["titulos"]!.Select(t => (int)t["pontos"]!).ToArray(),
                house["AGENDA"]!.Select(b => new AgendaBeatData
                {
                    Type = (string)b["t"] == "hist" ? BeatType.Story : (string)b["t"] == "livre" ? BeatType.Free : BeatType.End,
                    OrderId = (string)b["e"] ?? "",
                    Skip = (int?)b["s"] ?? 1,
                }).ToArray(),
                Load("common/options.json")["options"]!.Select(Option).ToArray(),
                ((JObject)house["FAMPRECO"]!).Properties().Select(p => new FamilyAmountData(p.Name, (int)p.Value)).ToArray(),
                gallerySplits.ToArray(),
                windows.Properties().Select(p => p.Name).ToArray(),
                windows.Properties().Select(p => Shape(p.Name, (JObject)p.Value)).ToArray(),
                house["DISCOS"]!.Select(d => new RecordContentData
                {
                    Id = (string)d["id"],
                    ForSale = ((int?)d["preco"] ?? 0) > 0 && (bool?)d["demo"] != false,
                    Price = (int?)d["preco"] ?? 0,
                }).ToArray(),
                Load("pt-BR/glassco.json")["tools"]!.Select(t => new ToolPriceData
                {
                    Id = (string)t["id"],
                    Price = t["preco"]?.Type == JTokenType.Integer ? (int)t["preco"] : 0,
                }).ToArray(),
                JObject.Parse(File.ReadAllText(PiecesPath))["pieces"]!["cases"]!.Select(c => new PieceCountData
                {
                    StainedGlass = (string)c["args"]![0], Cut = (string)c["args"]![1], Size = (int)c["args"]![2],
                    Scale = (string)c["args"]![3], Pieces = (int)c["result"]!,
                }).ToArray());
        }

        private static OptionDefinitionData Option(JToken o) => new OptionDefinitionData
        {
            Id = (string)o["id"],
            Values = o["values"]!.Select(v => (string)v).ToArray(),
            Scope = (string)o["scope"] switch
            {
                "table" => OptionScope.Table,
                "late" => OptionScope.Late,
                "newGame" => OptionScope.NewGame,
                _ => OptionScope.Preset,
            },
            Presets = o["presets"] is JObject presets
                ? presets.Properties()
                    .Where(p => PresetIds.TryParsePreset(p.Name, out _, out var forced) && forced == null)
                    .Select(p =>
                    {
                        PresetIds.TryParsePreset(p.Name, out var style, out _);
                        return new OptionPresetData { Style = style, Value = (string)p.Value };
                    }).ToArray()
                : new OptionPresetData[0],
            Tables = o["mesas"] is JObject tables
                ? tables.Properties()
                    .Where(p => PresetIds.TryParseTable(p.Name, out _))
                    .Select(p =>
                    {
                        PresetIds.TryParseTable(p.Name, out var level);
                        return new OptionTableData { Level = level, Value = (string)p.Value };
                    }).ToArray()
                : new OptionTableData[0],
        };

        private static JObject Load(string relativePath) =>
            JObject.Parse(File.ReadAllText(Path.Combine(DataDir, relativePath)));

        private static GlassAmounts Amounts(JToken obj)
        {
            var amounts = new GlassAmounts();
            foreach (var p in ((JObject)obj).Properties()) amounts.Set(p.Name, (double)p.Value);
            return amounts;
        }

        private static FamilyAmountData[] Data(GlassAmounts amounts) =>
            amounts.Families.Select(f => new FamilyAmountData(f, amounts.Get(f))).ToArray();
    }
}
