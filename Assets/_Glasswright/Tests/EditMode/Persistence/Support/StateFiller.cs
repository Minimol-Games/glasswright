using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Glasswright.Core.Economy;
using Glasswright.Core.Glass;
using Glasswright.Core.State;

namespace Glasswright.Persistence.Tests.Support
{
    /// <summary>
    /// Preenche por reflexão toda propriedade pública do estado com um valor diferente do padrão, inclusive as que a
    /// demo nunca toca (modo do vidro, economia desligada…). Propriedade nova no GameState entra sozinha no teste.
    /// </summary>
    public static class StateFiller
    {
        private static int _counter;

        public static GameState Filled()
        {
            var s = new GameState();
            Fill(s);
            return s;
        }

        private static void Fill(object target)
        {
            foreach (var p in target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0) continue;
                if (p.SetMethod != null && p.SetMethod.IsPublic)
                {
                    p.SetValue(target, Sample(p.PropertyType, p.GetValue(target)));
                    continue;
                }
                var current = p.GetValue(target);
                if (current != null && IsContainer(p.PropertyType)) AddSample(current);
            }
        }

        private static bool IsContainer(Type t) =>
            (typeof(IEnumerable).IsAssignableFrom(t) && t != typeof(string)) || t == typeof(GlassAmounts) || t == typeof(OrderedStages);

        private static object Sample(Type t, object current)
        {
            var nullable = Nullable.GetUnderlyingType(t);
            if (nullable != null) return Sample(nullable, null);
            if (t == typeof(string)) return "x" + (++_counter);
            if (t == typeof(int)) return current is int i && i == 7 ? 8 : 7;
            if (t == typeof(double)) return 1.25;
            if (t == typeof(bool)) return !(current is bool b && b);
            if (t.IsEnum)
            {
                var values = Enum.GetValues(t);
                return values.GetValue(values.Length - 1);
            }
            if (t == typeof(OrderPayment)) return new OrderPayment(105, 30, 40, 15, 20, 48);

            var obj = Activator.CreateInstance(t);
            if (IsContainer(t)) AddSample(obj);
            else Fill(obj);
            return obj;
        }

        private static bool IsGenericSet(Type t, out Type itemType)
        {
            foreach (var i in t.GetInterfaces())
                if (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ISet<>))
                {
                    itemType = i.GetGenericArguments()[0];
                    return true;
                }
            itemType = null;
            return false;
        }

        private static void AddSample(object container)
        {
            switch (container)
            {
                case GlassAmounts g:
                    g.Set("rb", 2.4).Set("az", 0.6);
                    return;
                case OrderedStages o:
                    o["E02"] = OrderStage.Built;
                    o["E01"] = OrderStage.Delivered;
                    return;
                case IDictionary d:
                {
                    var args = d.GetType().GetGenericArguments();
                    // Chaves enum (ex.: as folhas por cor da mesa de corte) saem fora da ordem dos valores.
                    if (args[0].IsEnum)
                    {
                        var values = Enum.GetValues(args[0]);
                        d[values.GetValue(values.Length - 1)] = Sample(args[1], null);
                        d[values.GetValue(0)] = Sample(args[1], null);
                        return;
                    }
                    d["k2"] = Sample(args[1], null);
                    d["k1"] = Sample(args[1], null);
                    return;
                }
                case IList l:
                {
                    var itemType = l.GetType().GetGenericArguments()[0];
                    l.Add(Sample(itemType, null));
                    l.Add(Sample(itemType, null));
                    return;
                }
                case ISet<string> set:
                    set.Add("V05");
                    set.Add("V02");
                    return;
                case IEnumerable when IsGenericSet(container.GetType(), out var itemType):
                    container.GetType().GetMethod("Add")!.Invoke(container, new[] { Sample(itemType, null) });
                    return;
                default:
                    throw new NotSupportedException("StateFiller: coleção sem exemplo: " + container.GetType());
            }
        }
    }
}
