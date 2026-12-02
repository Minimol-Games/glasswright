using System.Collections.Generic;
using Glasswright.Core.Bench.Cuts;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>
    /// D12 · o sort frio do Chrome com comparador aleatório. A sequência de referência foi registrada numa página
    /// nova do Chrome 158: [0,1,2,3].sort com os valores abaixo dá 1,3,0,2 comparando 1:0, 2:0, 3:0, 3:1.
    /// </summary>
    public sealed class V8SortTests
    {
        [Test]
        public void Sort_RandomComparator_MatchesChromeColdSequence()
        {
            var values = new Queue<double>(new[] { 0.1, 0.9, 0.2, 0.8 });
            var calls = new List<string>();
            var a = new List<int> { 0, 1, 2, 3 };

            V8Sort.Sort(a, (x, y) => { calls.Add($"{x}:{y}"); return values.Dequeue() - 0.5; });

            CollectionAssert.AreEqual(new[] { 1, 3, 0, 2 }, a);
            CollectionAssert.AreEqual(new[] { "1:0", "2:0", "3:0", "3:1" }, calls);
        }

        [Test]
        public void Sort_ConsistentComparator_SortsAscending()
        {
            var a = new List<int> { 5, 2, 7, 1, 3 };
            V8Sort.Sort(a, (x, y) => x - y);
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 5, 7 }, a);
        }

        [Test]
        public void Sort_EqualItems_KeepsOrder()
        {
            var a = new List<(int Key, char Tag)> { (1, 'a'), (0, 'b'), (1, 'c'), (0, 'd') };
            V8Sort.Sort(a, (x, y) => x.Key - y.Key);
            CollectionAssert.AreEqual(new[] { 'b', 'd', 'a', 'c' }, a.ConvertAll(x => x.Tag));
        }
    }
}
