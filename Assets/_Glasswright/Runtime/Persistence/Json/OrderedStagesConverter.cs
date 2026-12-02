using System;
using Glasswright.Core.State;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Glasswright.Persistence.Json
{
    /// <summary>
    /// Etapas das encomendas como objeto id → etapa, na ordem de chegada (de.o). <see cref="GameState.Orders"/> é só
    /// de leitura, então a leitura preenche a instância que já existe.
    /// </summary>
    internal sealed class OrderedStagesConverter : JsonConverter<OrderedStages>
    {
        public override void WriteJson(JsonWriter writer, OrderedStages value, JsonSerializer serializer)
        {
            writer.WriteStartObject();
            foreach (var id in value.Ids)
            {
                writer.WritePropertyName(id);
                writer.WriteValue(value[id].ToString());
            }
            writer.WriteEndObject();
        }

        public override OrderedStages ReadJson(JsonReader reader, Type objectType, OrderedStages existingValue, bool hasExistingValue,
            JsonSerializer serializer)
        {
            var obj = JObject.Load(reader);
            var result = hasExistingValue && existingValue != null ? existingValue : new OrderedStages();
            foreach (var p in obj.Properties())
            {
                if (!Enum.TryParse<OrderStage>(p.Value.Value<string>(), out var stage))
                    throw new JsonSerializationException($"etapa desconhecida para {p.Name}: {p.Value}");
                result[p.Name] = stage;
            }
            return result;
        }
    }
}
