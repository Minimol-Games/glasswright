using System.Collections;
using System.Reflection;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Glasswright.Persistence.Json
{
    /// <summary>
    /// Só entra no save o que pode voltar: propriedades com set, e coleções só de leitura (preenchidas no lugar).
    /// Valores calculados (ex.: <c>GalleryBoard.Key</c>) ficam de fora.
    /// </summary>
    internal sealed class SaveContractResolver : DefaultContractResolver
    {
        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            var property = base.CreateProperty(member, memberSerialization);
            if (!property.Writable && !IsFilledInPlace(property.PropertyType)) property.Ignored = true;
            return property;
        }

        private static bool IsFilledInPlace(System.Type t) =>
            (typeof(IEnumerable).IsAssignableFrom(t) && t != typeof(string)) || t == typeof(GlassAmounts) || t == typeof(OrderedStages);
    }
}
