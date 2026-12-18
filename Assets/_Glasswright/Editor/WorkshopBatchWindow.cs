using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Glasswright.Editor
{
    // M07 · estudo da reimportação incremental da loja. Consome lotes completos (com o marcador PRONTO) gerados pelo
    // gw_ponte.py fora de Assets e troca só o conteúdo dos FBX e das texturas listados, no mesmo caminho, mantendo os
    // .meta (GUID, remapeamento de materiais, configurações). Antes guarda cópia; depois confere; se a conferência
    // falhar, devolve a cópia. Exclusões e conflitos bloqueiam o lote: nada é apagado automaticamente.
    public sealed class WorkshopBatchWindow : EditorWindow
    {
        public const string ModelsDir = "Assets/_Glasswright/Art/Models/LookDev/Shop";
        public const string TexturesDir = "Assets/_Glasswright/Art/Textures/LookDev";
        public const string PrefabPath = "Assets/_Glasswright/Prefabs/House/Shop/LookDev/Room_Shop_LookDev.prefab";
        private const string PrefKey = "Glasswright.M07.Lotes";
        private const string DefaultLotes = @"D:\Minimol\Projetos\GlassWright\work\LookUnity\M07\lotes";

        private Vector2 _scroll;
        private string _selected;
        private string _report = "";
        private bool _confirmExclusions;

        public static string LotesDir
        {
            get => EditorPrefs.GetString(PrefKey, DefaultLotes);
            set => EditorPrefs.SetString(PrefKey, value);
        }

        [MenuItem("Glasswright/Arte/Oficina • Revisar troca")]
        public static void Open() => GetWindow<WorkshopBatchWindow>("Oficina • Troca");

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Lotes: " + LotesDir, EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Pasta…", EditorStyles.toolbarButton))
                {
                    var p = EditorUtility.OpenFolderPanel("Pasta dos lotes", LotesDir, "");
                    if (!string.IsNullOrEmpty(p)) LotesDir = p;
                }
            }
            var lotes = Directory.Exists(LotesDir) ? Directory.GetDirectories(LotesDir).OrderBy(d => d).ToArray() : Array.Empty<string>();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(240)))
                {
                    foreach (var d in lotes)
                    {
                        var name = Path.GetFileName(d);
                        var tag = !File.Exists(Path.Combine(d, "PRONTO")) ? "  (incompleto)"
                            : File.Exists(Path.Combine(d, "aplicado.json")) ? "  ✓ aplicado" : "";
                        if (GUILayout.Toggle(_selected == d, name + tag, "Button") && _selected != d)
                        {
                            _selected = d;
                            _report = Review(d).Text;
                        }
                    }
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    if (_selected != null)
                    {
                        _confirmExclusions = EditorGUILayout.ToggleLeft("Revisei as exclusões deste lote (não apaga nada; só deixa o FBX trocar)", _confirmExclusions);
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            if (GUILayout.Button("Revisar")) _report = Review(_selected).Text;
                            if (GUILayout.Button("Aplicar lote")) _report = Apply(_selected, _confirmExclusions);
                            if (GUILayout.Button("Desfazer lote")) _report = Revert(_selected);
                        }
                    }
                    _scroll = EditorGUILayout.BeginScrollView(_scroll);
                    EditorGUILayout.TextArea(_report, GUILayout.ExpandHeight(true));
                    EditorGUILayout.EndScrollView();
                }
            }
        }

        // ------------------------------------------------------------------ revisão (sem escrita)
        public sealed class Plan
        {
            public readonly List<(string src, string dst, string sha)> Files = new List<(string, string, string)>();
            public readonly List<string> Blocks = new List<string>();
            public readonly List<string> Exclusions = new List<string>();
            public readonly StringBuilder Log = new StringBuilder();
            public string Text => Log.ToString();
        }

        public static Plan Review(string lote)
        {
            var plan = new Plan();
            var log = plan.Log;
            log.AppendLine("Lote " + Path.GetFileName(lote));
            if (!File.Exists(Path.Combine(lote, "PRONTO"))) { plan.Blocks.Add("lote incompleto (sem PRONTO)"); log.AppendLine("BLOQUEADO: lote incompleto"); return plan; }
            var j = JObject.Parse(File.ReadAllText(Path.Combine(lote, "lote.json")));
            log.AppendLine($"Fonte: {j["fonte"]} · cena {j["cena"]} · quadro {j["frame"]} · gerado {j["gerado"]}");
            var registry = Registry();
            foreach (var f in j["fbx"] ?? new JArray())
            {
                var name = (string)f["fbx"];
                var src = Path.Combine(lote, "fbx", name);
                var dst = ModelsDir + "/" + name;
                Check(plan, registry, src, dst, (string)f["sha256"], "FBX");
            }
            foreach (var t in j["texturas"] ?? new JArray())
            {
                var file = (string)t["arquivo"];
                var src = Path.Combine(lote, "texturas", file);
                var dst = AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir })
                    .Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileName(p) == file);
                if (dst == null) { plan.Blocks.Add("textura sem destino: " + file); log.AppendLine("BLOQUEADO: textura nova sem destino na Unity (criar à mão): " + file); continue; }
                Check(plan, registry, src, dst, (string)t["sha256"], "Textura");
            }
            foreach (var e in j["exclusoes_pendentes"] ?? new JArray())
            {
                var rem = string.Join(", ", e["removidos"].Select(x => (string)x));
                var ren = string.Join(", ", e["renomeados"].Select(x => (string)x));
                plan.Exclusions.Add($"{e["gw_id"]}: removidos [{rem}] renomeados [{ren}]");
            }
            if (plan.Exclusions.Count > 0)
            {
                log.AppendLine("EXCLUSÕES (revisar overrides e gameplay antes; a ferramenta não apaga nada):");
                foreach (var e in plan.Exclusions) log.AppendLine("  " + e);
            }
            var dif = j["diferencas"];
            if (dif != null)
            {
                foreach (var a in dif["alteradas"] ?? new JArray())
                    log.AppendLine($"  {a["gw_id"]}: alterados {a["alterados"].Count()} · novos {a["novos"].Count()} · removidos {a["removidos"].Count()}");
                foreach (var w in dif["avisos"] ?? new JArray()) log.AppendLine("  aviso: " + w);
            }
            if (plan.Files.Count == 0 && plan.Blocks.Count == 0) log.AppendLine("Nada a trocar.");
            return plan;
        }

        private static void Check(Plan plan, JObject registry, string src, string dst, string sha, string kind)
        {
            var log = plan.Log;
            if (!File.Exists(src) || Sha(src) != sha) { plan.Blocks.Add("arquivo do lote corrompido: " + src); log.AppendLine($"BLOQUEADO: {kind} do lote não confere com o lote.json: {Path.GetFileName(src)}"); return; }
            if (!File.Exists(dst)) { plan.Blocks.Add("destino inexistente: " + dst); log.AppendLine($"BLOQUEADO: {kind} novo, sem destino ({dst}); criar e montar à mão"); return; }
            var cur = Sha(dst);
            var last = (string)registry[dst];
            if (last != null && last != cur)
            {
                plan.Blocks.Add("destino mudou fora da ponte: " + dst);
                log.AppendLine($"BLOQUEADO: {dst} mudou depois da última troca registrada (conflito). Comparar à mão.");
                return;
            }
            if (cur == sha) { log.AppendLine($"  igual em bytes, ignorado: {dst}"); return; }
            plan.Files.Add((src, dst, sha));
            log.AppendLine($"  {kind}: {dst}  (GUID {AssetDatabase.AssetPathToGUID(dst)} mantido)");
        }

        // ------------------------------------------------------------------ aplicar e desfazer
        public static string Apply(string lote, bool confirmExclusions)
        {
            var plan = Review(lote);
            var log = plan.Log;
            if (File.Exists(Path.Combine(lote, "aplicado.json"))) return log.AppendLine("Já aplicado. Use Desfazer antes de reaplicar.").ToString();
            if (plan.Blocks.Count > 0) return log.AppendLine("NADA APLICADO.").ToString();
            if (plan.Exclusions.Count > 0 && !confirmExclusions) return log.AppendLine("NADA APLICADO: o lote tem exclusões; revise e confirme.").ToString();
            if (plan.Files.Count == 0) return log.AppendLine("Nada a aplicar.").ToString();

            var before = Snapshot();
            var backup = Path.Combine(lote, "anterior");
            Directory.CreateDirectory(backup);
            var registry = Registry();
            var applied = new JArray();
            foreach (var (_, dst, _) in plan.Files)
            {
                File.Copy(dst, Path.Combine(backup, Path.GetFileName(dst)), true);
                File.Copy(dst + ".meta", Path.Combine(backup, Path.GetFileName(dst) + ".meta"), true);
            }
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var (src, dst, sha) in plan.Files)
                {
                    var meta = File.ReadAllText(dst + ".meta");
                    File.Copy(src, dst, true);
                    if (File.ReadAllText(dst + ".meta") != meta) throw new Exception(".meta mudou: " + dst);
                    applied.Add(new JObject { ["destino"] = dst, ["sha256"] = sha, ["guid"] = AssetDatabase.AssetPathToGUID(dst) });
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            foreach (var (_, dst, _) in plan.Files) AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

            var after = Snapshot();
            var problems = Compare(before, after, plan.Files.Select(f => f.dst).ToList(), log);
            if (problems > 0)
            {
                log.AppendLine($"CONFERÊNCIA FALHOU ({problems}). Devolvendo a cópia anterior…");
                Restore(lote, plan.Files.Select(f => f.dst));
                var restored = Snapshot();
                log.AppendLine(SameState(before, restored) ? "Estado anterior restaurado e conferido." : "ATENÇÃO: o estado restaurado difere do anterior.");
                return log.ToString();
            }
            foreach (var a in applied) registry[(string)a["destino"]] = a["sha256"];
            SaveRegistry(registry);
            File.WriteAllText(Path.Combine(lote, "aplicado.json"), new JObject
            {
                ["quando"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), ["arquivos"] = applied, ["relatorio"] = log.ToString()
            }.ToString());
            log.AppendLine("APLICADO. Cópia anterior em " + backup);
            return log.ToString();
        }

        public static string Revert(string lote)
        {
            var log = new StringBuilder("Desfazer " + Path.GetFileName(lote) + "\n");
            var mark = Path.Combine(lote, "aplicado.json");
            if (!File.Exists(mark)) return log.AppendLine("Lote não aplicado.").ToString();
            var j = JObject.Parse(File.ReadAllText(mark));
            var dsts = j["arquivos"].Select(a => (string)a["destino"]).ToList();
            var registry = Registry();
            foreach (var d in dsts)
                if (Sha(d) != (string)registry[d]) return log.AppendLine($"BLOQUEADO: {d} mudou depois do lote; desfazer à mão.").ToString();
            Restore(lote, dsts);
            foreach (var d in dsts) registry[d] = Sha(d);
            SaveRegistry(registry);
            File.Move(mark, Path.Combine(lote, "desfeito_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".json"));
            log.AppendLine("Desfeito: " + string.Join(", ", dsts.Select(Path.GetFileName)));
            return log.ToString();
        }

        private static void Restore(string lote, IEnumerable<string> dsts)
        {
            var backup = Path.Combine(lote, "anterior");
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var d in dsts)
                {
                    File.Copy(Path.Combine(backup, Path.GetFileName(d)), d, true);
                    File.Copy(Path.Combine(backup, Path.GetFileName(d) + ".meta"), d + ".meta", true);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            foreach (var d in dsts) AssetDatabase.ImportAsset(d, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        }

        // ------------------------------------------------------------------ conferência
        public sealed class State
        {
            public readonly Dictionary<string, string> Assets = new Dictionary<string, string>();   // caminho → impressão
            public readonly Dictionary<string, string> Renderers = new Dictionary<string, string>(); // caminho no prefab → malha, materiais, sombra
            public int Overrides, OrphanOverrides, MissingMeshes, MissingMaterials, ShadowOff;
        }

        public static State Snapshot()
        {
            var s = new State();
            foreach (var p in Directory.GetFiles(ModelsDir, "*.fbx")) s.Assets[p.Replace('\\', '/')] = ModelPrint(p.Replace('\\', '/'));
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesDir }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                s.Assets[p] = $"{AssetDatabase.AssetPathToGUID(p)} {t.width}x{t.height} {t.format} {t.imageContentsHash}";
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var model = prefab.transform.Find("LookDev_Model");
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = r is MeshRenderer ? r.GetComponent<MeshFilter>()?.sharedMesh : (r as SkinnedMeshRenderer)?.sharedMesh;
                if (mesh == null) s.MissingMeshes++;
                s.MissingMaterials += r.sharedMaterials.Count(m => m == null);
                if (r.shadowCastingMode == ShadowCastingMode.Off) s.ShadowOff++;
                var path = AnimationUtility.CalculateTransformPath(r.transform, model);
                var t = r.transform; var p = model.InverseTransformPoint(t.position); var q = (Quaternion.Inverse(model.rotation) * t.rotation).eulerAngles;
                s.Renderers[path] = $"{(mesh ? mesh.name + ":" + mesh.vertexCount : "-")}@({p.x:F4},{p.y:F4},{p.z:F4})/({q.x:F2},{q.y:F2},{q.z:F2}) [{string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}] {r.shadowCastingMode}";
            }
            var mods = PrefabUtility.GetPropertyModifications(prefab) ?? Array.Empty<PropertyModification>();
            s.Overrides = mods.Length;
            s.OrphanOverrides = mods.Count(m => m.target == null);
            return s;
        }

        private static string ModelPrint(string path)
        {
            var sb = new StringBuilder(AssetDatabase.AssetPathToGUID(path));
            if (AssetImporter.GetAtPath(path) is ModelImporter mi) sb.Append(" remaps=").Append(mi.GetExternalObjectMap().Count);
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().OrderBy(m => m.name))
            {
                var v = m.vertices;
                double sx = 0, sy = 0, sz = 0;
                for (int i = 0; i < v.Length; i++) { sx += v[i].x * (1 + i % 7); sy += v[i].y * (1 + i % 5); sz += v[i].z * (1 + i % 3); }
                sb.Append($"|{m.name}:{m.vertexCount}:{m.subMeshCount}:{sx:F3}:{sy:F3}:{sz:F3}");
            }
            return sb.ToString();
        }

        private static int Compare(State a, State b, List<string> changed, StringBuilder log)
        {
            int problems = 0;
            foreach (var kv in a.Assets)
            {
                b.Assets.TryGetValue(kv.Key, out var nb);
                var same = nb == kv.Value;
                if (changed.Contains(kv.Key))
                {
                    if (nb == null) { problems++; log.AppendLine("  ERRO: sumiu " + kv.Key); }
                    else if (nb.Split(' ')[0] != kv.Value.Split(' ')[0]) { problems++; log.AppendLine("  ERRO: GUID mudou " + kv.Key); }
                    else if (kv.Key.EndsWith(".fbx") && !nb.Contains("|")) { problems++; log.AppendLine("  ERRO: FBX sem malhas depois da importação " + kv.Key); }
                    else log.AppendLine($"  trocado: {Path.GetFileName(kv.Key)} {(same ? "(conteúdo igual ao anterior)" : "(conteúdo novo)")}");
                }
                else if (!same) { problems++; log.AppendLine("  ERRO: asset fora do lote mudou " + kv.Key); }
            }
            int rChanged = 0;
            foreach (var kv in a.Renderers)
            {
                if (!b.Renderers.TryGetValue(kv.Key, out var nb)) { log.AppendLine("  renderer sumiu do prefab: " + kv.Key); rChanged++; continue; }
                if (nb != kv.Value)
                {
                    rChanged++;
                    var oldMats = kv.Value.Substring(kv.Value.IndexOf('[')); var newMats = nb.Substring(nb.IndexOf('['));
                    if (oldMats != newMats) { problems++; log.AppendLine($"  ERRO: materiais ou sombra mudaram em {kv.Key}: {kv.Value} → {nb}"); }
                    else log.AppendLine($"  peça alterada: {kv.Key} ({kv.Value.Split(' ')[0]} → {nb.Split(' ')[0]})");
                }
            }
            foreach (var k in b.Renderers.Keys.Except(a.Renderers.Keys)) { log.AppendLine("  renderer novo no prefab: " + k); rChanged++; }
            log.AppendLine($"  renderers: {a.Renderers.Count} → {b.Renderers.Count}, alterados {rChanged}; sombra desligada {a.ShadowOff} → {b.ShadowOff}");
            log.AppendLine($"  overrides do prefab {a.Overrides} → {b.Overrides}; órfãos {a.OrphanOverrides} → {b.OrphanOverrides}; malhas faltando {a.MissingMeshes} → {b.MissingMeshes}; materiais faltando {a.MissingMaterials} → {b.MissingMaterials}");
            if (b.MissingMeshes > a.MissingMeshes) { problems++; log.AppendLine("  ERRO: malhas faltando no prefab"); }
            if (b.MissingMaterials > a.MissingMaterials) { problems++; log.AppendLine("  ERRO: materiais faltando no prefab"); }
            if (b.OrphanOverrides > a.OrphanOverrides) log.AppendLine("  aviso: overrides órfãos (peça removida ou renomeada); revisar no prefab");
            if (b.ShadowOff != a.ShadowOff && b.Renderers.Count == a.Renderers.Count) { problems++; log.AppendLine("  ERRO: overrides de sombra mudaram"); }
            return problems;
        }

        private static bool SameState(State a, State b) =>
            a.Assets.Count == b.Assets.Count && a.Assets.All(kv => b.Assets.TryGetValue(kv.Key, out var v) && v == kv.Value)
            && a.Renderers.Count == b.Renderers.Count && a.Renderers.All(kv => b.Renderers.TryGetValue(kv.Key, out var v) && v == kv.Value)
            && a.Overrides == b.Overrides && a.ShadowOff == b.ShadowOff;

        // ------------------------------------------------------------------ registro das trocas (fora de Assets)
        private static string RegistryPath => Path.Combine(LotesDir, "registro.json");

        private static JObject Registry() => File.Exists(RegistryPath) ? JObject.Parse(File.ReadAllText(RegistryPath)) : new JObject();

        private static void SaveRegistry(JObject r) => File.WriteAllText(RegistryPath, r.ToString());

        public static string Sha(string path)
        {
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
        }
    }
}
