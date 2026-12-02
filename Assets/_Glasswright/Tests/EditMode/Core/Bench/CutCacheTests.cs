using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Tests.Support;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D12 · cache das últimas mesas cortadas (HTML: B6 com o Map E4, 10 entradas).</summary>
    public sealed class CutCacheTests
    {
        [Test]
        public void Get_SameRequest_ReturnsSameInstance()
        {
            var cache = new CutCache();
            var glass = HtmlWindows.Get("V01");
            Assert.AreSame(cache.Get(glass, CutKind.Lead, 0), cache.Get(glass, CutKind.Lead, 0));
            Assert.AreEqual(1, cache.Count);
        }

        [Test]
        public void Get_ClassicWithFigures_IsAnotherEntry()
        {
            var cache = new CutCache();
            var glass = HtmlWindows.Get("V01");
            var plain = cache.Get(glass, CutKind.Classic, 9);
            var withFigures = cache.Get(glass, CutKind.Classic, 9, HtmlFigures.Set);
            Assert.AreNotSame(plain, withFigures);
            Assert.AreSame(cache.Get(glass, CutKind.Lead, 0), cache.Get(glass, CutKind.Lead, 0, HtmlFigures.Set),
                "figuras só mudam a chave do clássico");
        }

        [Test]
        public void Get_MoreThanCapacity_DropsTheLeastRecentlyUsed()
        {
            var cache = new CutCache();
            var glass = HtmlWindows.Get("V01");
            var first = cache.Get(glass, CutKind.Lead, 0);
            var second = cache.Get(glass, CutKind.Lead, 1);
            for (var size = 2; size < CutCache.Capacity; size++) cache.Get(glass, CutKind.Lead, size);
            Assert.AreSame(first, cache.Get(glass, CutKind.Lead, 0), "usado de novo: vira o mais recente");

            cache.Get(glass, CutKind.Lead, 99);

            Assert.AreEqual(CutCache.Capacity, cache.Count);
            Assert.AreSame(first, cache.Get(glass, CutKind.Lead, 0));
            Assert.AreNotSame(second, cache.Get(glass, CutKind.Lead, 1), "o mais antigo saiu e foi gerado de novo");
        }
    }
}
