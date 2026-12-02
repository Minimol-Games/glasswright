using System;
using Glasswright.Core.Glass;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Glasswright.Persistence.Json
{
    /// <summary>Quantidades de vidro como objeto família → m², na ordem das famílias (a ordem aparece na tela).</summary>
    internal sealed class GlassAmountsConverter : JsonConverter<GlassAmounts>
    {
        public override void WriteJson(JsonWriter writer, GlassAmounts value, JsonSerializer serializer)
        {
            writer.WriteStartObject();
            foreach (var family in value.Families)
            {
                writer.WritePropertyName(family);
                writer.WriteValue(value.Get(family));
            }
            writer.WriteEndObject();
        }

        public override GlassAmounts ReadJson(JsonReader reader, Type objectType, GlassAmounts existingValue, bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null) return null;
            var obj = JObject.Load(reader);
            var result = hasExistingValue && existingValue != null && existingValue.Count == 0 ? existingValue : new GlassAmounts();
            foreach (var p in obj.Properties()) result.Set(p.Name, p.Value.Value<double>());
            return result;
        }
    }
}
