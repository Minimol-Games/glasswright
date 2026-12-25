using System.Collections.Generic;
using System.Linq;
using Glasswright.Core.Economy;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Newtonsoft.Json.Linq;

namespace Glasswright.Core.Tests.Support
{
    /// <summary>
    /// Converte o estado do HTML (snapshot { de, fs } do traço) em GameState e de volta, só para os campos que o
    /// Core modela. Usado pelos testes de fluxo: estado de antes → regra do Core → comparar com o de depois.
    /// </summary>
    public static class HtmlState
    {
        /// <summary>Chaves do snapshot que o Core modela (prefixo de. / fs.).</summary>
        public static readonly string[] ModeledKeys =
        {
            "de.coins", "de.accepted", "de.measured", "de.built", "de.panels", "de.lit", "de.shipped", "de.installed",
            "de.cur", "de.kind", "de.mail", "de.mailDone", "de.o", "de.pend", "de.thanksQ", "de.wall", "de.sheets",
            "de.hour", "de.beat", "de.adaPostal", "de.haleCartao", "de.galLib", "de.lojaDia", "de.desp", "de.vid",
            "de.gal", "de.prs", "de.galN", "de.vidHale", "de.discos",
            "fs.dia", "fs.prestigio", "fs.galJa", "fs.galVit",
        };

        private static readonly string[] BoardStages = { "cartao", "montado", "caixote" };

        private static readonly string[] Panels = { "none", "mesa", "patio", "caixote", "carroca", "inst" };
        private static readonly string[] Stages = { null, "carta", "aceita", "medida", "montada", "entregue" };
        private static readonly string[] MailKinds = { "ada", "enc", "agr", "pag", "pres", "postal", "car", "disco" };

        /// <summary>O snapshot de depois de uma chamada: o de antes com as chaves que mudaram ("de.x"/"fs.x") trocadas.</summary>
        public static JObject After(JObject before, JObject changes)
        {
            var after = (JObject)before.DeepClone();
            foreach (var p in changes.Properties())
            {
                var part = p.Name.Substring(0, 2);
                var field = p.Name.Substring(3);
                ((JObject)after[part]!)[field] = p.Value.DeepClone();
            }
            return after;
        }

        /// <summary>Uma linha do livro de pedidos da Glass Co. (de.lista8: { g, i, q } ou { id }).</summary>
        public static OrderBookLine OrderBookLine(JObject l) => Truthy(l["g"])
            ? new OrderBookLine { Sheet = l.Value<int>("i"), SquareMeters = l.Value<double>("q") }
            : new OrderBookLine { ToolId = l.Value<string>("id") };

        public static GameState FromSnapshot(JObject snapshot)
        {
            var de = (JObject)snapshot["de"]!;
            var fs = (JObject)snapshot["fs"]!;
            var s = new GameState
            {
                Day = fs.Value<int?>("dia") ?? 1,
                Prestige = fs.Value<int?>("prestigio") ?? 0,
                Coins = de.Value<int?>("coins") ?? 0,
                Beat = de["beat"]?.Type == JTokenType.Integer ? de.Value<int>("beat") : (int?)null,
                Hour = de.Value<int?>("hour") ?? 0,
                CurrentOrder = de.Value<string>("cur"),
                CurrentKind = de.Value<string>("kind") switch { "cidade" => OrderKind.City, "carta" => OrderKind.Letter, _ => OrderKind.None },
                Accepted = de.Value<bool?>("accepted") ?? false,
                Measured = de.Value<bool?>("measured") ?? false,
                Built = de.Value<bool?>("built") ?? false,
                Lit = de.Value<bool?>("lit") ?? false,
                Shipped = de.Value<bool?>("shipped") ?? false,
                Installed = de.Value<bool?>("installed") ?? false,
                Panels = (PanelsLocation)System.Math.Max(0, System.Array.IndexOf(Panels, de.Value<string>("panels") ?? "none")),
                MailDone = de.Value<bool?>("mailDone") ?? false,
                AdaPostcardSent = Truthy(de["adaPostal"]),
                HaleCardSent = Truthy(de["haleCartao"]),
                GalleryUnlocked = Truthy(de["galLib"]),
                ShopOpenDay = de["lojaDia"]?.Type == JTokenType.Integer ? de.Value<int>("lojaDia") : (int?)null,
                GalleryShipments = de.Value<int?>("galN") ?? 0,
                End = de.Value<bool?>("fim") ?? false,
                GlassCoAccount = Truthy(de["vidHale"]),
                ActiveBoard = de["gal"] is JObject gal ? Board(gal) : null,
            };
            foreach (var l in Items(de["lista8"])) s.OrderBook.Add(OrderBookLine((JObject)l));
            foreach (var b in Items(de["prs"])) s.BoardRack.Add(Board((JObject)b));
            if (de["discos"] is JObject discos)
            {
                foreach (var id in Items(discos["tem"])) s.OwnedRecords.Add(id.Value<string>());
                foreach (var o in Items(discos["ped"]))
                    s.OrderedRecords.Add(new RecordOrder { RecordId = o.Value<string>("id"), ArrivalDay = o.Value<int>("chega"), Mailed = Truthy(o["mail"]) });
            }
            foreach (var p in Props(fs["galJa"])) s.GallerySold[p.Name] = p.Value.Value<int>();
            foreach (var p in Props(fs["galVit"])) s.GalleryShownDesigns.Add(p.Name);

            foreach (var p in Props(de["o"])) s.Orders[p.Name] = (OrderStage)System.Array.IndexOf(Stages, p.Value.Value<string>());
            foreach (var p in Props(de["sheets"])) s.Sheets[p.Name] = p.Value.Value<int>();
            foreach (var p in Props(de["desp"])) s.DispatchDay[p.Name] = p.Value.Value<int>();
            foreach (var m in Items(de["mail"])) s.Mail.Add(Mail((JObject)m));
            foreach (var p in Items(de["pend"])) s.Pending.Add(new PendingPayment
            {
                OrderId = p.Value<string>("eid"), Total = p.Value<int?>("total") ?? 0, Mailed = p.Value<bool?>("mailed") ?? false,
                Gallery = Truthy(p["gal"]), Parts = Parts(p["partes"]), RecordsOnly = p.Value<string>("eco") == "recordes",
            });
            foreach (var t in Items(de["thanksQ"])) s.ThanksQueue.Add(new ThanksNote
            {
                OrderId = t.Value<string>("eid"), Wait = t.Value<bool?>("wait") ?? false, Mailed = t.Value<bool?>("mailed") ?? false,
            });
            foreach (var w in Items(de["wall"])) s.Wall.Add(new WallItem { IsPhoto = w.Value<string>("t") == "foto", OrderId = w.Value<string>("eid") });

            foreach (var p in Props(fs["encomendas"]))
                s.BenchOrders[p.Name] = new BenchOrderRecord
                {
                    Size = p.Value["tamanho"]?.Type == JTokenType.Integer ? p.Value.Value<int>("tamanho") : (int?)null,
                    ShortScale = p.Value.Value<string>("escala") == "curta",
                    Pieces = p.Value["pecas"]?.Type == JTokenType.Integer ? p.Value.Value<int>("pecas") : (int?)null,
                };

            if (de["vid"] is JObject vid)
            {
                s.Glass = new GlassState
                {
                    Stock = HtmlData.Amounts(vid["stock"]!),
                    Ordered = vid["pedido"] is JObject ped ? HtmlData.Amounts(ped) : null,
                    Cargo = vid["carga"] is JObject car ? HtmlData.Amounts(car) : null,
                    AcceptedWithoutGlass = vid.Value<string>("semV"),
                    HadShortage = vid.Value<string>("teveFalta"),
                };
                foreach (var g in Items(vid["guard"])) s.Glass.Guarded.Add(g.Value<string>());
            }
            return s;
        }

        /// <summary>Projeção do GameState no formato do HTML, só com as chaves modeladas.</summary>
        public static JObject ToSnapshotKeys(GameState s)
        {
            var o = new JObject();
            foreach (var id in s.Orders.Ids) o[id] = Stages[(int)s.Orders[id]];
            var r = new JObject
            {
                ["de.coins"] = s.Coins, ["de.accepted"] = s.Accepted, ["de.measured"] = s.Measured, ["de.built"] = s.Built,
                ["de.panels"] = Panels[(int)s.Panels], ["de.lit"] = s.Lit, ["de.shipped"] = s.Shipped, ["de.installed"] = s.Installed,
                ["de.cur"] = s.CurrentOrder, ["de.kind"] = s.CurrentKind switch { OrderKind.City => "cidade", OrderKind.Letter => "carta", _ => null },
                ["de.mail"] = new JArray(s.Mail.Select(MailJson)), ["de.mailDone"] = s.MailDone, ["de.o"] = o,
                ["de.pend"] = new JArray(s.Pending.Select(PendJson)),
                ["de.thanksQ"] = new JArray(s.ThanksQueue.Select(t => Strip(new JObject { ["eid"] = t.OrderId, ["wait"] = t.Wait, ["mailed"] = t.Mailed }))),
                ["de.wall"] = new JArray(s.Wall.Select(w => new JObject { ["t"] = w.IsPhoto ? "foto" : "carta", ["eid"] = w.OrderId })),
                ["de.sheets"] = new JObject(s.Sheets.Select(kv => new JProperty(kv.Key, kv.Value))),
                ["de.hour"] = s.Hour, ["de.beat"] = s.Beat, ["de.adaPostal"] = s.AdaPostcardSent, ["de.haleCartao"] = s.HaleCardSent,
                ["de.galLib"] = s.GalleryUnlocked, ["de.lojaDia"] = s.ShopOpenDay,
                ["de.desp"] = new JObject(s.DispatchDay.Select(kv => new JProperty(kv.Key, kv.Value))),
                ["de.vid"] = s.Glass == null ? null : new JObject
                {
                    ["stock"] = Amounts(s.Glass.Stock), ["pedido"] = Amounts(s.Glass.Ordered), ["carga"] = Amounts(s.Glass.Cargo),
                    ["guard"] = new JArray(s.Glass.Guarded), ["semV"] = s.Glass.AcceptedWithoutGlass, ["teveFalta"] = s.Glass.HadShortage,
                },
                ["de.gal"] = s.ActiveBoard == null ? null : BoardJson(s.ActiveBoard),
                ["de.prs"] = new JArray(s.BoardRack.Select(BoardJson)),
                ["de.galN"] = s.GalleryShipments, ["de.vidHale"] = s.GlassCoAccount,
                ["de.discos"] = s.OwnedRecords.Count == 0 && s.OrderedRecords.Count == 0 ? null : RecordsJson(s.OwnedRecords, s.OrderedRecords),
                ["fs.dia"] = s.Day, ["fs.prestigio"] = s.Prestige,
                ["fs.galJa"] = new JObject(s.GallerySold.Select(kv => new JProperty(kv.Key, kv.Value))),
                ["fs.galVit"] = new JObject(s.GalleryShownDesigns.Select(v => new JProperty(v, 1))),
            };
            return r;
        }

        /// <summary>
        /// Normaliza um valor do HTML para comparar com a projeção: booleanos "truthy" (1/true), campos que o Core
        /// não modela dentro de objetos (vid.seen, vid.fala, pend.eco…) e ausente = null.
        /// </summary>
        public static JToken Normalize(string key, JToken value)
        {
            if (value == null || value.Type == JTokenType.Null || value.Type == JTokenType.Undefined) return Default(key);
            switch (key)
            {
                case "de.adaPostal": case "de.haleCartao": case "de.galLib": case "de.vidHale": return Truthy(value);
                case "de.gal": return value is JObject g ? BoardJson(Board(g)) : JValue.CreateNull();
                case "de.discos":
                {
                    var d = (JObject)value;
                    return RecordsJson(
                        Items(d["tem"]).Select(t => t.Value<string>()).ToList(),
                        Items(d["ped"]).Select(o => new RecordOrder { RecordId = o.Value<string>("id"), ArrivalDay = o.Value<int>("chega"), Mailed = Truthy(o["mail"]) }).ToList());
                }
                case "de.prs": return new JArray(((JArray)value).Select(b => BoardJson(Board((JObject)b))));
                case "de.vid":
                {
                    var v = (JObject)value;
                    return new JObject
                    {
                        ["stock"] = v["stock"], ["pedido"] = NullIfEmpty(v["pedido"]), ["carga"] = NullIfEmpty(v["carga"]),
                        ["guard"] = v["guard"] ?? new JArray(), ["semV"] = v["semV"], ["teveFalta"] = v["teveFalta"],
                    };
                }
                case "de.pend": return new JArray(((JArray)value).Select(p => PendJson(FromPend((JObject)p))));
                case "de.mail": return new JArray(((JArray)value).Select(m => MailJson(Mail((JObject)m))));
                case "de.thanksQ": return new JArray(((JArray)value).Select(t => Strip(new JObject { ["eid"] = t["eid"], ["wait"] = t.Value<bool?>("wait") ?? false, ["mailed"] = t.Value<bool?>("mailed") ?? false })));
                case "de.wall": return new JArray(((JArray)value).Select(w => new JObject { ["t"] = w["t"], ["eid"] = w["eid"] }));
                default: return value;
            }
        }

        private static JToken Default(string key) => key switch
        {
            "de.desp" => new JObject(), "de.sheets" => new JObject(), "de.o" => new JObject(),
            "de.mail" => new JArray(), "de.pend" => new JArray(), "de.thanksQ" => new JArray(), "de.wall" => new JArray(),
            "de.adaPostal" => false, "de.haleCartao" => false, "de.galLib" => false, "de.vidHale" => false,
            "de.prs" => new JArray(), "de.galN" => 0, "fs.galJa" => new JObject(), "fs.galVit" => new JObject(),
            _ => JValue.CreateNull(),
        };

        private static JObject RecordsJson(List<string> owned, List<RecordOrder> ordered) => new JObject
        {
            ["tem"] = new JArray(owned),
            ["ped"] = new JArray(ordered.Select(o => Strip(new JObject { ["id"] = o.RecordId, ["chega"] = o.ArrivalDay, ["mail"] = o.Mailed ? 1 : (int?)null }))),
        };

        private static GalleryBoard Board(JObject g) => new GalleryBoard
        {
            StainedGlass = g.Value<string>("vitral"), Cut = g.Value<string>("corte"), Size = g.Value<int?>("tamanho") ?? 0,
            Scale = g.Value<string>("escala"), Pieces = g.Value<int?>("pecas") ?? 0,
            Stage = (BoardStage)System.Math.Max(0, System.Array.IndexOf(BoardStages, g.Value<string>("estado"))),
            Value = g.Value<int?>("valor") ?? 0, AlreadySold = g.Value<bool?>("ja") ?? false,
            Need = g["need"] is JObject n ? HtmlData.Amounts(n) : new GlassAmounts(), Debited = Truthy(g["deb"]),
        };

        private static JObject BoardJson(GalleryBoard b) => new JObject
        {
            ["vitral"] = b.StainedGlass, ["corte"] = b.Cut, ["tamanho"] = b.Size, ["escala"] = b.Scale, ["pecas"] = b.Pieces,
            ["estado"] = BoardStages[(int)b.Stage], ["valor"] = b.Value, ["ja"] = b.AlreadySold,
            ["need"] = new JObject(b.Need.Families.Select(f => new JProperty(f, b.Need.Get(f)))), ["deb"] = b.Debited,
        };

        private static PendingPayment FromPend(JObject p) => new PendingPayment
        {
            OrderId = p.Value<string>("eid"), Total = p.Value<int?>("total") ?? 0, Mailed = p.Value<bool?>("mailed") ?? false,
            Gallery = Truthy(p["gal"]), Parts = Parts(p["partes"]),
        };

        private static JObject PendJson(PendingPayment p) => Strip(new JObject
        {
            ["eid"] = p.OrderId, ["total"] = p.Total, ["mailed"] = p.Mailed, ["gal"] = p.Gallery ? true : null,
            ["partes"] = p.Parts.HasValue ? new JObject { ["carta"] = p.Parts.Value.Letter, ["pecas"] = p.Parts.Value.Pieces, ["sujas"] = p.Parts.Value.Dirty, ["nivel"] = p.Parts.Value.Level } : null,
        });

        private static MailItem Mail(JObject m) => new MailItem
        {
            Kind = (MailKind)System.Array.IndexOf(MailKinds, m.Value<string>("k")),
            OrderId = m.Value<string>("eid"),
            OrderIds = m["eids"] is JArray a ? a.Select(x => x.Value<string>()).ToList() : null,
            LetterId = m.Value<string>("id"),
            Gallery = Truthy(m["gal"]),
            Package = m["pkg"] is JArray pk ? pk.Select(x => x.Value<string>()).ToList() : null,
            RecordIds = m["ids"] is JArray rid ? rid.Select(x => x.Value<string>()).ToList() : null,
        };

        private static JObject MailJson(MailItem m) => Strip(new JObject
        {
            ["k"] = MailKinds[(int)m.Kind], ["eid"] = m.OrderId, ["eids"] = m.OrderIds == null ? null : new JArray(m.OrderIds),
            ["id"] = m.LetterId, ["gal"] = m.Gallery ? true : null, ["pkg"] = m.Package == null ? null : new JArray(m.Package),
            ["ids"] = m.RecordIds == null ? null : new JArray(m.RecordIds),
        });

        private static OrderPayment? Parts(JToken t) => t is JObject p
            ? new OrderPayment(0, p.Value<int>("carta"), p.Value<int>("pecas"), p.Value<int>("sujas"), p.Value<int>("nivel"), 0)
            : (OrderPayment?)null;

        private static JToken Amounts(GlassAmounts a) =>
            a == null || a.Count == 0 ? (JToken)JValue.CreateNull() : new JObject(a.Families.Select(f => new JProperty(f, a.Get(f))));

        private static JToken NullIfEmpty(JToken t) => t is JObject o && o.Count > 0 ? o : JValue.CreateNull();

        private static JObject Strip(JObject o)
        {
            foreach (var p in o.Properties().Where(p => IsNull(p.Value)).ToList()) p.Remove();
            return o;
        }

        /// <summary>Nulo de qualquer forma: ausente, JSON null ou JValue com valor nulo (string C# null).</summary>
        public static bool IsNull(JToken t) => t == null || t.Type == JTokenType.Null || (t is JValue v && v.Value == null);

        private static bool Truthy(JToken t) =>
            t != null && (t.Type == JTokenType.Boolean ? t.Value<bool>() : t.Type == JTokenType.Integer ? t.Value<int>() != 0 : t.Type == JTokenType.String);

        private static IEnumerable<JProperty> Props(JToken t) => t is JObject o ? o.Properties() : Enumerable.Empty<JProperty>();

        private static IEnumerable<JToken> Items(JToken t) => t is JArray a ? a : Enumerable.Empty<JToken>();
    }
}
