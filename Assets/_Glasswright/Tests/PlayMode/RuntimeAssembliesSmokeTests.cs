using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine.Assemblies;

namespace Glasswright.PlayMode.Tests
{
    /// <summary>
    /// Fumaça: todos os assemblies de runtime do jogo estão carregados no Play Mode.
    /// </summary>
    public sealed class RuntimeAssembliesSmokeTests
    {
        private static readonly string[] RuntimeAssemblies =
        {
            "Glasswright.Core", "Glasswright.Framework", "Glasswright.Audio", "Glasswright.Persistence",
            "Glasswright.UI", "Glasswright.Bench", "Glasswright.House", "Glasswright.Characters",
            "Glasswright.Platform", "Glasswright.App"
        };

        [Test]
        public void RuntimeAssemblies_AreLoaded()
        {
            var loaded = CurrentAssemblies.GetLoadedAssemblies().Select(a => a.GetName().Name).ToList();
            foreach (var name in RuntimeAssemblies)
                Assert.Contains(name, loaded, $"Assembly {name} não foi carregado.");
        }
    }
}
