using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Glasswright.Core.Glass;
using Glasswright.Core.State;
using Newtonsoft.Json.Linq;

namespace Glasswright.Persistence.Tests.Support
{
    /// <summary>
    /// Retrato do estado por reflexão, independente do serializador do save: lê toda propriedade pública,
    /// então um campo que o save esquece aparece como diferença (R5: todo o estado é salvo).
    /// </summary>
    public static class StateDump
    {
        public static JToken Of(object value)
        {
            switch (value)
            {
                case null: return JValue.CreateNull();
                case string str: return new JValue(str);
                case Enum e: return new JValue(e.ToString());
                case bool or int or long or double or float: return new JValue(value);
                case GlassAmounts g:
                    return new JObject(g.Families.Select(f => new JProperty(f, g.Get(f))));
                case OrderedStages o:
                    return new JObject(o.Ids.Select(id => new JProperty(id, o[id].ToString())));
                case IDictionary d:
                {
                    var obj = new JObject();
                    foreach (DictionaryEntry kv in d) obj.Add(kv.Key.ToString(), Of(kv.Value));
                    return obj;
                }
                case IEnumerable items:
                {
                    var arr = items.Cast<object>().Select(Of).ToList();
                    // Conjuntos não têm ordem: compara ordenado.
                    if (IsSet(value.GetType())) arr = arr.OrderBy(t => t.ToString(), StringComparer.Ordinal).ToList();
                    return new JArray(arr);
                }
            }

            var result = new JObject();
            foreach (var p in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0) continue;
                result.Add(p.Name, Of(p.GetValue(value)));
            }
            return result;
        }

        private static bool IsSet(Type t) =>
            t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ISet<>));
    }
}
