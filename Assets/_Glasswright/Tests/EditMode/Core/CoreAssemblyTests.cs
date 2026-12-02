using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine.Assemblies;

namespace Glasswright.Core.Tests
{
    /// <summary>
    /// O assembly compilado do Core só pode depender da BCL e do Unity.Mathematics (CONVENCOES §4).
    /// Complementa o teste de asmdef: este olha as referências reais geradas pelo compilador.
    /// </summary>
    public sealed class CoreAssemblyTests
    {
        private static readonly string[] AllowedPrefixes =
        {
            // Na Unity 6.6 o pacote Mathematics é o módulo UnityEngine.MathematicsModule.
            "mscorlib", "netstandard", "System", "Unity.Mathematics", "UnityEngine.MathematicsModule"
        };

        [Test]
        public void CoreAssembly_ReferencesOnlyBclAndMathematics()
        {
            var core = CurrentAssemblies.GetLoadedAssemblies().Single(a => a.GetName().Name == "Glasswright.Core");

            var forbidden = core.GetReferencedAssemblies()
                .Select(r => r.Name)
                .Where(n => !AllowedPrefixes.Any(p => n.StartsWith(p, StringComparison.Ordinal)))
                .ToList();

            Assert.IsEmpty(forbidden, "Glasswright.Core referencia: " + string.Join(", ", forbidden));
        }
    }
}
