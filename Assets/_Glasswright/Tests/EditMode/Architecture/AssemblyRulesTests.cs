using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Glasswright.Architecture.Tests
{
    /// <summary>
    /// Regras de dependência entre assemblies (CONVENCOES §4) e separação editor/runtime (§1, §9).
    /// Lê os .asmdef e os .cs do projeto direto do disco, então vale mesmo para assemblies ainda sem código.
    /// </summary>
    public sealed class AssemblyRulesTests
    {
        private const string Root = "Assets/_Glasswright";

        // Módulos de feature: não podem se referenciar entre si; só o App conhece todos.
        private static readonly string[] FeatureModules =
        {
            "Glasswright.Audio", "Glasswright.Persistence", "Glasswright.UI", "Glasswright.Bench",
            "Glasswright.House", "Glasswright.Characters", "Glasswright.Platform"
        };

        private static readonly string[] ExpectedAssemblies =
        {
            "Glasswright.Core", "Glasswright.Framework", "Glasswright.App", "Glasswright.Editor"
        };

        [Serializable]
        private sealed class AsmdefData
        {
            public string name;
            public string[] references = Array.Empty<string>();
            public string[] includePlatforms = Array.Empty<string>();
        }

        private sealed class Asmdef
        {
            public string Path;
            public string Directory;
            public string RawText;
            public AsmdefData Data;
            public bool IsEditorOnly => Data.includePlatforms.Length == 1 && Data.includePlatforms[0] == "Editor";
            public bool IsTest => Data.name.EndsWith(".Tests", StringComparison.Ordinal);
        }

        private static List<Asmdef> LoadAll() =>
            System.IO.Directory.GetFiles(Root, "*.asmdef", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .Select(p =>
                {
                    var text = File.ReadAllText(p);
                    return new Asmdef
                    {
                        Path = p,
                        Directory = System.IO.Path.GetDirectoryName(p)!.Replace('\\', '/'),
                        RawText = text,
                        Data = JsonUtility.FromJson<AsmdefData>(text)
                    };
                })
                .ToList();

        private static Asmdef Get(List<Asmdef> all, string name) => all.Single(a => a.Data.name == name);

        [Test]
        public void ExpectedAssemblies_Exist()
        {
            var names = LoadAll().Select(a => a.Data.name).ToList();
            foreach (var expected in ExpectedAssemblies.Concat(FeatureModules))
                Assert.Contains(expected, names, $"Assembly {expected} não existe (CONVENCOES §4).");
        }

        [Test]
        public void Core_ReferencesOnlyUnityMathematics()
        {
            var core = Get(LoadAll(), "Glasswright.Core");
            CollectionAssert.IsSubsetOf(core.Data.references, new[] { "Unity.Mathematics" },
                "Glasswright.Core só pode referenciar Unity.Mathematics.");
        }

        [Test]
        public void FeatureModules_DoNotReferenceEachOther()
        {
            var all = LoadAll();
            foreach (var module in FeatureModules)
            {
                var others = Get(all, module).Data.references.Intersect(FeatureModules).ToList();
                Assert.IsEmpty(others, $"{module} referencia outro módulo de feature: {string.Join(", ", others)}.");
            }
        }

        [Test]
        public void RuntimeAssemblies_DoNotReferenceAppOrEditorOrTests()
        {
            foreach (var asm in LoadAll().Where(a => !a.IsEditorOnly && !a.IsTest && a.Data.name != "Glasswright.App"))
            {
                var bad = asm.Data.references
                    .Where(r => r == "Glasswright.App" || r.EndsWith(".Editor", StringComparison.Ordinal) ||
                                r.EndsWith(".Tests", StringComparison.Ordinal) || r.StartsWith("UnityEditor", StringComparison.Ordinal))
                    .ToList();
                Assert.IsEmpty(bad, $"{asm.Data.name} (runtime) referencia: {string.Join(", ", bad)}.");
            }
        }

        [Test]
        public void EditorAndEditModeTestAssemblies_AreEditorOnly()
        {
            foreach (var asm in LoadAll().Where(a => a.Data.name == "Glasswright.Editor" || a.Path.Contains("/Tests/EditMode/")))
                Assert.IsTrue(asm.IsEditorOnly, $"{asm.Data.name} precisa de includePlatforms: [\"Editor\"].");
        }

        [Test]
        public void OwnAssemblies_AreNotAutoReferenced()
        {
            foreach (var asm in LoadAll())
                StringAssert.Contains("\"autoReferenced\": false", asm.RawText,
                    $"{asm.Data.name} deve ter autoReferenced: false (CONVENCOES §4).");
        }

        [Test]
        public void RuntimeScripts_DoNotUseUnityEditor()
        {
            var editorDirs = LoadAll().Where(a => a.IsEditorOnly).Select(a => a.Directory + "/").ToList();
            var usingEditor = new Regex(@"^\s*using\s+UnityEditor", RegexOptions.Multiline);

            var offenders = System.IO.Directory.GetFiles(Root, "*.cs", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/'))
                .Where(p => !editorDirs.Any(d => p.StartsWith(d, StringComparison.Ordinal)))
                .Where(p => usingEditor.IsMatch(File.ReadAllText(p)))
                .ToList();

            Assert.IsEmpty(offenders, "Script de runtime usando UnityEditor:\n" + string.Join("\n", offenders));
        }

        [Test]
        public void Core_DoesNotDependOnSceneApis()
        {
            // Core pode usar Unity.Mathematics (que depende do UnityEngine), mas não APIs de cena/objeto.
            var banned = new Regex(@"\b(MonoBehaviour|ScriptableObject|GameObject|Transform|Resources|Time\.|Debug\.|PlayerPrefs|Application\.)\b|using\s+UnityEngine\s*;");
            var offenders = System.IO.Directory.GetFiles(Root + "/Core", "*.cs", SearchOption.AllDirectories)
                .Where(p => banned.IsMatch(File.ReadAllText(p)))
                .ToList();

            Assert.IsEmpty(offenders, "Core usando API de cena do UnityEngine:\n" + string.Join("\n", offenders));
        }
    }
}
