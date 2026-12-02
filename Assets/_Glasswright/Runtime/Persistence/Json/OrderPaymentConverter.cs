using System;
using Glasswright.Core.Economy;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Glasswright.Persistence.Json
{
    /// <summary>Partes do pagamento (struct imutável do Core, também como <c>OrderPayment?</c>): lida pelo construtor.</summary>
    internal sealed class OrderPaymentConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType) =>
            objectType == typeof(OrderPayment) || objectType == typeof(OrderPayment?);

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value == null)
            {
                writer.WriteNull();
                return;
            }
            var p = (OrderPayment)value;
            new JObject
            {
                [nameof(OrderPayment.Total)] = p.Total,
                [nameof(OrderPayment.Letter)] = p.Letter,
                [nameof(OrderPayment.Pieces)] = p.Pieces,
                [nameof(OrderPayment.Dirty)] = p.Dirty,
                [nameof(OrderPayment.Level)] = p.Level,
                [nameof(OrderPayment.PieceCount)] = p.PieceCount,
            }.WriteTo(writer);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                if (objectType == typeof(OrderPayment)) throw new JsonSerializationException("pagamento nulo");
                return null;
            }
            var o = JObject.Load(reader);
            int Get(string key) => o[key]?.Value<int>() ?? throw new JsonSerializationException("pagamento sem " + key);
            return new OrderPayment(Get(nameof(OrderPayment.Total)), Get(nameof(OrderPayment.Letter)), Get(nameof(OrderPayment.Pieces)),
                Get(nameof(OrderPayment.Dirty)), Get(nameof(OrderPayment.Level)), Get(nameof(OrderPayment.PieceCount)));
        }
    }
}
