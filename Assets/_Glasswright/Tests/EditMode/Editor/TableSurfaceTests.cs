using System.IO;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Bench.Cuts;
using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Bench.Table;
using Glasswright.Core.Tests.Support;
using Glasswright.Framework.Content;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using Unity.Mathematics;
using UnityEngine;

namespace Glasswright.Editor.Tests
{
    /// <summary>
    /// D13 · o fundo da mesa (prefab Bench/Table: câmera, madeira, luz do tampo e tabuleiro) desenhado pela Unity
    /// contra o _desenharFundo do HTML em Tests/Golden/bench-table (960 × 540, pxr 0,5, tirado por
    /// Tools/extract/extract-bench-table.mjs), e a mesa com a silhueta e as peças encaixadas contra o desenhar em
    /// Tests/Golden/bench-pieces (Tools/extract/extract-bench-pieces.mjs), e as peças soltas contra
    /// Tests/Golden/bench-loose (Tools/extract/extract-bench-loose.mjs), e as tiras de chumbo e os feltros do corte de
    /// estrutura contra Tests/Golden/bench-lead (Tools/extract/extract-bench-lead.mjs), e a caixa de vidros com o vidro
    /// dentro contra Tests/Golden/bench-box (Tools/extract/extract-bench-box.mjs), e o brilho que corre a rede de
    /// chumbo contra Tests/Golden/bench-shine (Tools/extract/extract-bench-shine.mjs), e as soltas esmaecidas (radial com
    /// foco, vidro na caixa) contra Tests/Golden/bench-fade (Tools/extract/extract-bench-fade.mjs), e os anéis do radial
    /// contra Tests/Golden/bench-rings (Tools/extract/extract-bench-rings.mjs), e a mesa completa contra
    /// Tests/Golden/bench-complete (Tools/extract/extract-bench-complete.mjs), e o chumbo do corte de chumbo dos
    /// desenhos da v10 contra Tests/Golden/bench-lead-v10 (Tools/extract/extract-bench-lead-v10.mjs), e a sujeira das peças
    /// soltas (D03) contra Tests/Golden/bench-dirt-frames (Tools/extract/extract-bench-dirt-frames.mjs). A paridade é por média: a
    /// madeira reduzida pelo drawImage do Chrome e amostrada pela Unity não dá exatamente os mesmos pixels.
    /// </summary>
    public sealed class TableSurfaceTests
    {
        private const string PrefabPath = "Assets/_Glasswright/Prefabs/Bench/Table.prefab";
        private const string GoldenDir = "Assets/_Glasswright/Tests/Golden/bench-table";
        private const string PiecesGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-pieces";
        private const string LooseGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-loose";
        private const string LeadGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-lead";
        private const string DirtGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-dirt-frames";
        private const string BoxGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-box";
        private const string ShineGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-shine";
        private const string FadeGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-fade";
        private const string RingsGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-rings";
        private const string CompleteGoldenDir = "Assets/_Glasswright/Tests/Golden/bench-complete";
        private const string LeadV10GoldenDir = "Assets/_Glasswright/Tests/Golden/bench-lead-v10";
        private const string CatalogPath = "Assets/_Glasswright/Data/StainedGlassCatalog.asset";

        // Com a madeira sem mipmap, como o padrão do canvas, a diferença fica perto de 0,5 nível e 98% dos pixels a
        // até 8 níveis em todas as câmeras.
        private const double MaxMeanDifference = 1.5;
        private const double MinCloseFraction = 0.95;

        // Com as peças encaixadas a diferença fica nas bordas finas (chumbo, frestas entre peças, traço tracejado), que o
        // HTML reamostra duas vezes (sprite → camada → tela): média de 0,7 a 1,1 nível e 92–97% dos pixels a até 8.
        private const double PiecesMaxMeanDifference = 2;
        private const double PiecesMinCloseFraction = 0.88;

        // A sujeira (D03): no miolo do tabuleiro, média de 0,3 a 0,9 nível e 97–99% dos pixels a até 8; sem a sujeira,
        // 84–92%.
        private static readonly RectInt DirtArea = new RectInt(250, 100, 460, 340);
        private const double DirtMaxMeanDifference = 1.5;
        private const double DirtMinCloseFraction = 0.95;

        private static JObject GoldenFile => Golden.File("bench-table");

        [TestCase("inicio")]
        [TestCase("casa")]
        [TestCase("perto")]
        [TestCase("longe-apagada")]
        [TestCase("alto-contraste")]
        public void Render_GoldenCamera_MatchesDesenharFundo(string name)
        {
            var c = ((JArray)GoldenFile["cases"]!).First(t => (string)t["name"]! == name);
            var cam = c["cam"]!;
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                var rig = root.GetComponent<TableCameraRig>();
                var surface = root.GetComponent<TableSurface>();
                rig.Model.Restore((double)cam["z"]!, (double)cam["tx"]!, (double)cam["ty"]!);
                rig.Model.Tilted = false; // o golden é o canvas do fundo, antes do transform da mesa 3D
                surface.Lit = (bool)c["lit"]!;
                surface.TableLight = 1;
                surface.HighContrast = (bool?)c["contrast"] ?? false;
                var camera = rig.Camera;
                camera.scene = root.scene;
                camera.targetTexture = rt;
                rig.Apply(rt.width, rt.height);
                surface.Apply();
                camera.Render();
                camera.targetTexture = null;

                var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                expected.LoadImage(File.ReadAllBytes($"{GoldenDir}/{name}.png"));
                ArtComparison.AssertClose(expected, Read(rt), name, MaxMeanDifference, MinCloseFraction);
            }
            finally
            {
                rt.Release();
                Object.DestroyImmediate(rt);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [TestCase("v04-metade")]
        [TestCase("v04-perto-apagada")]
        [TestCase("v01-quase")]
        public void Render_PlacedPieces_MatchesDesenhar(string name)
        {
            // Tests/Golden/bench-pieces: o quadro inteiro do desenhar com metade (ou quase todas) as peças encaixadas
            // e as soltas escondidas, com movimento reduzido (fio parado em 0,9), pxr 0,5 e sem a mesa 3D.
            var c = ((JArray)Golden.File("bench-pieces")["cases"]!).First(t => (string)t["name"]! == name);
            var cam = c["cam"]!;
            var glass = AssetDatabase.LoadAssetAtPath<StainedGlassCatalog>(CatalogPath).Get((string)c["window"]!);
            var cut = CutGenerator.Generate(glass, CutKind.Classic, (int)c["size"]!, HtmlFigures.Set);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var surface = root.GetComponent<TableSurface>();
            try
            {
                var rig = root.GetComponent<TableCameraRig>();
                SetReducedMotion(rig); // antes da câmera: o OnValidate do rig refaz a inclinação
                rig.Model.Restore((double)cam["z"]!, (double)cam["tx"]!, (double)cam["ty"]!);
                rig.Model.Tilted = false;
                surface.Lit = (bool)c["lit"]!;
                surface.TableLight = (float)c["light"]!;
                surface.FixedQuality = (double)c["quality"]!;
                surface.Show(glass, CutKind.Classic, cut.Pieces);
                foreach (var i in (JArray)c["placed"]!) surface.Place((int)i);
                var camera = rig.Camera;
                camera.scene = root.scene;
                camera.targetTexture = rt;
                rig.Apply(rt.width, rt.height);
                surface.Apply();
                camera.Render();
                camera.targetTexture = null;

                var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                expected.LoadImage(File.ReadAllBytes($"{PiecesGoldenDir}/{name}.png"));
                ArtComparison.AssertClose(expected, Read(rt), name, PiecesMaxMeanDifference, PiecesMinCloseFraction);
            }
            finally
            {
                surface.Release();
                rt.Release();
                Object.DestroyImmediate(rt);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [TestCase("v04-monte")]
        [TestCase("v04-espalhadas-perto-apagada")]
        [TestCase("v01-espalhadas")]
        public void Render_LoosePieces_MatchesDesenhar(string name)
        {
            // Tests/Golden/bench-loose: o quadro inteiro do desenhar com as peças soltas onde o jogo as pôs (com giros e
            // viradas) e parte delas encaixada, movimento reduzido, pxr 0,5 e sem a mesa 3D.
            var c = ((JArray)Golden.File("bench-loose")["cases"]!).First(t => (string)t["name"]! == name);
            var cam = c["cam"]!;
            var glass = AssetDatabase.LoadAssetAtPath<StainedGlassCatalog>(CatalogPath).Get((string)c["window"]!);
            var cut = CutGenerator.Generate(glass, CutKind.Classic, (int)c["size"]!, HtmlFigures.Set);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var surface = root.GetComponent<TableSurface>();
            try
            {
                var rig = root.GetComponent<TableCameraRig>();
                SetReducedMotion(rig);
                rig.Model.Restore((double)cam["z"]!, (double)cam["tx"]!, (double)cam["ty"]!);
                rig.Model.Tilted = false;
                surface.Lit = (bool)c["lit"]!;
                surface.TableLight = (float)c["light"]!;
                surface.FixedQuality = (double)c["quality"]!;
                surface.Show(glass, CutKind.Classic, cut.Pieces);
                foreach (var i in (JArray)c["placed"]!) surface.Place((int)i);
                surface.SetLoose(((JArray)c["loose"]!).Select(l => new LoosePiece((int)l[0]!,
                    new double2((double)l[1]!, (double)l[2]!), (double)l[3]!, (int)l[4]! == 1)));
                var camera = rig.Camera;
                camera.scene = root.scene;
                camera.targetTexture = rt;
                rig.Apply(rt.width, rt.height);
                surface.Apply();
                camera.Render();
                camera.targetTexture = null;

                var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                expected.LoadImage(File.ReadAllBytes($"{LooseGoldenDir}/{name}.png"));
                ArtComparison.AssertClose(expected, Read(rt), name, PiecesMaxMeanDifference, PiecesMinCloseFraction);
            }
            finally
            {
                surface.Release();
                rt.Release();
                Object.DestroyImmediate(rt);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [TestCase("v04-fuligem-perto")]
        [TestCase("v04-fuligem-apagada")]
        [TestCase("v01-cera")]
        [TestCase("v06-sal-musgo-poeira")]
        [TestCase("v04-encaixadas")]
        [TestCase("v04-encaixadas-apagada")]
        public void Render_DirtyPieces_MatchesDesenhar(string name)
        {
            // Tests/Golden/bench-dirt-frames: peças sujas soltas no tabuleiro, esfregadas, úmidas, com o brilho da célula
            // limpa e uma recém-limpa acesa, pelo roteiro do golden repetido nas máscaras (D03). Nos casos "encaixadas",
            // as sujas no alvo ficam fora da camada do vidro e são desenhadas sozinhas, antes das soltas.
            var c = ((JArray)Golden.File("bench-dirt-frames")["cases"]!).First(t => (string)t["name"]! == name);
            var cam = c["cam"]!;
            var glass = AssetDatabase.LoadAssetAtPath<StainedGlassCatalog>(CatalogPath).Get((string)c["window"]!);
            var cut = CutGenerator.Generate(glass, CutKind.Classic, (int)c["size"]!, HtmlFigures.Set);
            var seed = (uint)(int)c["seed"]!;
            var dirt = ((JArray)c["dirt"]!).ToDictionary(d => (int)d["index"]!, d =>
            {
                var piece = cut.Pieces[(int)d["index"]!];
                var box = PieceSpriteLayout.ForPaths(glass, piece.Piece.Polygons, 1);
                var bb = new double4(box.X, box.Y, box.Width, box.Height);
                var inside = DirtMask.InsideFor(bb, q => piece.Piece.Polygons.Any(poly => Polygons.Contains(poly, q.x, q.y)));
                var mask = new DirtMask(inside, DirtMask.SeedFor(piece.Id, seed),
                    DirtKinds.FromHtmlId((string)d["kind"]!), box: bb);
                foreach (JArray op in (JArray)d["ops"]!)
                {
                    var a = op.Skip(1).Select(x => (double)x).ToArray();
                    switch ((string)op[0]!)
                    {
                        case "esfregar":
                            mask.Rub(a[0], a[1], a[2], a[3], a.Length > 4 ? a[4] : 0, a.Length > 5 ? a[5] : 0);
                            break;
                        case "atualizar":
                            mask.Update(a[0]);
                            break;
                        case "limparTudo":
                            mask.CleanAll();
                            break;
                    }
                }
                return (mask, glow: (double)d["glow"]!, placed: (bool?)d["placed"] ?? false,
                    at: d["x"] != null ? new double2((double)d["x"]!, (double)d["y"]!) : default);
            });
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var surface = root.GetComponent<TableSurface>();
            try
            {
                var rig = root.GetComponent<TableCameraRig>();
                SetReducedMotion(rig);
                rig.Model.Restore((double)cam["z"]!, (double)cam["tx"]!, (double)cam["ty"]!);
                rig.Model.Tilted = false;
                surface.Lit = (bool)c["lit"]!;
                surface.TableLight = (float)c["light"]!;
                surface.FixedQuality = (double)c["quality"]!;
                surface.Show(glass, CutKind.Classic, cut.Pieces);
                if (c["placed"] is JArray placed)
                    foreach (var i in placed) surface.Place((int)i);
                // Como o desenhar do HTML: a encaixada limpa e seca volta à camada do vidro.
                foreach (var d in dirt.Where(d => d.Value.placed && d.Value.mask.Clean && !d.Value.mask.Active))
                    surface.Place(d.Key);
                var placedDirty = dirt.Where(d => d.Value.placed && (!d.Value.mask.Clean || d.Value.mask.Active)).Select(d => new LoosePiece(d.Key, d.Value.at, 0,
                    false, dirt: d.Value.mask, cleanGlow: d.Value.glow, placed: true));
                surface.SetLoose(placedDirty.Concat(((JArray)c["loose"]!).Select(l =>
                {
                    var i = (int)l[0]!;
                    var has = dirt.TryGetValue(i, out var d);
                    return new LoosePiece(i, new double2((double)l[1]!, (double)l[2]!), (double)l[3]!, (int)l[4]! == 1,
                        dirt: has ? d.mask : null, cleanGlow: has ? d.glow : 0);
                })).ToList());
                var camera = rig.Camera;
                camera.scene = root.scene;
                camera.targetTexture = rt;
                rig.Apply(rt.width, rt.height);
                surface.Apply();
                camera.Render();
                camera.targetTexture = null;

                var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                expected.LoadImage(File.ReadAllBytes($"{DirtGoldenDir}/{name}.png"));
                // Só o miolo do tabuleiro, onde estão as sujas: no quadro inteiro a sujeira pesa pouco na média.
                var actual = Read(rt);
                var area = c["crop"] is JArray k
                    ? new RectInt((int)k[0]!, (int)k[1]!, (int)k[2]!, (int)k[3]!)
                    : DirtArea;
                var expectedArea = Crop(expected, area);
                var actualArea = Crop(actual, area);
                Object.DestroyImmediate(expected);
                Object.DestroyImmediate(actual);
                // Com a camada do vidro encaixado no recorte, a tolerância é a das peças (bordas da camada).
                var withLayer = c["placed"] != null;
                ArtComparison.AssertClose(expectedArea, actualArea, name,
                    withLayer ? PiecesMaxMeanDifference : DirtMaxMeanDifference,
                    withLayer ? PiecesMinCloseFraction : DirtMinCloseFraction);
            }
            finally
            {
                surface.Release();
                rt.Release();
                Object.DestroyImmediate(rt);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [TestCase("v05-tiras-soltas")]
        [TestCase("v05-rede-metade-perto-apagada")]
        [TestCase("v05-rede-e-vidro")]
        public void Render_LeadStrips_MatchesDesenhar(string name)
        {
            // Tests/Golden/bench-lead: o corte de estrutura com os feltros, as tiras de chumbo soltas (só o sprite) ou
            // encaixadas (a camada do chumbo com gwChumboRel) e parte do vidro no lugar; o resto do vidro escondido e a
            // caixa de vidros aberta. Movimento reduzido, pxr 0,5 e sem a mesa 3D.
            var c = ((JArray)Golden.File("bench-lead")["cases"]!).First(t => (string)t["name"]! == name);
            var cam = c["cam"]!;
            var glass = AssetDatabase.LoadAssetAtPath<StainedGlassCatalog>(CatalogPath).Get((string)c["window"]!);
            var cut = CutGenerator.Generate(glass, CutKind.Structure, (int)c["size"]!);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var surface = root.GetComponent<TableSurface>();
            try
            {
                var rig = root.GetComponent<TableCameraRig>();
                SetReducedMotion(rig);
                rig.Model.Restore((double)cam["z"]!, (double)cam["tx"]!, (double)cam["ty"]!);
                rig.Model.Tilted = false;
                surface.Lit = (bool)c["lit"]!;
                surface.TableLight = (float)c["light"]!;
                surface.FixedQuality = (double)c["quality"]!;
                surface.Show(glass, CutKind.Structure, cut.Pieces, cut.Panels);
                surface.SetFelts(((JArray)c["felts"]!).Select(f => new double4((double)f[0]!, (double)f[1]!,
                    (double)f[2]!, (double)f[3]!)));
                foreach (var i in (JArray)c["placedLead"]!) surface.PlaceLead((int)i);
                foreach (var i in (JArray)c["placed"]!) surface.Place((int)i);
                surface.SetLoose(((JArray)c["loose"]!).Select(l => new LoosePiece((int)l[0]!,
                    new double2((double)l[1]!, (double)l[2]!), (double)l[3]!, false, true)));
                var camera = rig.Camera;
                camera.scene = root.scene;
                camera.targetTexture = rt;
                rig.Apply(rt.width, rt.height);
                surface.Apply();
                camera.Render();
                camera.targetTexture = null;

                var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                expected.LoadImage(File.ReadAllBytes($"{LeadGoldenDir}/{name}.png"));
                ArtComparison.AssertClose(expected, Read(rt), name, PiecesMaxMeanDifference, PiecesMinCloseFraction);
            }
            finally
            {
                surface.Release();
                rt.Release();
                Object.DestroyImmediate(rt);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [TestCase("v05-caixa-fechada")]
        [TestCase("v05-caixa-abrindo-perto")]
        [TestCase("v05-caixa-apagada")]
        public void Render_GlassBox_MatchesDesenhar(string name)
        {
            // Tests/Golden/bench-box: o corte de estrutura com o vidro no monte dentro da caixa, o fundo da caixa antes
            // das soltas e a tampa depois delas, fechada ou abrindo (caixaAberta), sem o rótulo "VIDROS". Movimento
            // reduzido, pxr 0,5 e sem a mesa 3D.
            RenderStructure("bench-box", BoxGoldenDir, name);
        }

        [TestCase("v05-brilho-comeco")]
        [TestCase("v05-brilho-meio")]
        [TestCase("v05-brilho-perto-apagada")]
        public void Render_NetworkShine_MatchesBrilhoRede(string name)
        {
            // Tests/Golden/bench-shine: a rede de chumbo inteira com o brilho dourado no meio do caminho (redeBrilho),
            // somado por cima das camadas, e a caixa de vidros fechada.
            RenderStructure("bench-shine", ShineGoldenDir, name);
        }

        [TestCase("v05-estrutura-vidro-fora")]
        [TestCase("v04-radial-foco")]
        [TestCase("v04-radial-foco-anel1-apagada")]
        public void Render_FadedLoosePieces_MatchDesenharPeca(string name)
        {
            // Tests/Golden/bench-fade: as soltas com o alfa b do _desenharPeca em todos os passos: o vidro fora da caixa
            // antes de ela abrir (esmaecida, ,45) e os anéis do radial depois do ativo com o foco ligado (,32).
            RenderStructure("bench-fade", FadeGoldenDir, name);
        }

        [TestCase("v04-anel0")]
        [TestCase("v04-anel2-perto")]
        [TestCase("v01-anel1-apagada")]
        [TestCase("v04-anel1-de-perto")]
        [TestCase("v04-completo")]
        public void Render_RadialRings_MatchDesenhar(string name)
        {
            // Tests/Golden/bench-rings: o contorno dos anéis fora do ativo no fundo e o anel ativo em dourado por cima
            // das camadas, com o pulso em ,5 (movimento reduzido); completo, só os contornos.
            RenderStructure("bench-rings", RingsGoldenDir, name);
        }

        [TestCase("v04-acendendo")]
        [TestCase("v04-aceso-perto")]
        [TestCase("v01-surgindo")]
        [TestCase("v04-surgindo-apagada")]
        public void Render_CompleteTable_MatchesDesenhar(string name)
        {
            // Tests/Golden/bench-complete: com todas as peças encaixadas, o vitral inteiro por cima das camadas com
            // K2(tCompleto / ,6) (inteiro no movimento reduzido) e, acesa, o florescer em screen com min(,42, ,42·acesa).
            RenderStructure("bench-complete", CompleteGoldenDir, name);
        }

        [TestCase("v01-metade")]
        [TestCase("v05-vazia-apagada")]
        [TestCase("v02-quase-perto")]
        [TestCase("v09-metade-perto-apagada")]
        public void Render_V10LeadCut_MatchesGw10Chumbo(string name)
        {
            // Tests/Golden/bench-lead-v10: no corte de chumbo dos desenhos da v10 o chumbo se fecha em volta de cada
            // encaixada e o perfil em U contorna a silhueta, depois do vidro e antes do bloom.
            RenderStructure("bench-lead-v10", LeadV10GoldenDir, name);
        }

        // Um golden da mesa (corte de estrutura, ou o do campo cut) com a caixa (open), o brilho da rede (shine, se
        // houver), o anel ativo do radial (active, se houver), as tiras e o vidro encaixados e as soltas [tira, índice, x, y, ângulo, verso, alfa (se houver)].
        private static void RenderStructure(string file, string dir, string name)
        {
            var c = ((JArray)Golden.File(file)["cases"]!).First(t => (string)t["name"]! == name);
            var cam = c["cam"]!;
            var glass = AssetDatabase.LoadAssetAtPath<StainedGlassCatalog>(CatalogPath).Get((string)c["window"]!);
            var kind = (string)c["cut"] switch
            {
                "radial" => CutKind.Radial,
                "classico" => CutKind.Classic,
                "chumbo" => CutKind.Lead,
                _ => CutKind.Structure,
            };
            var cut = CutGenerator.Generate(glass, kind, (int)c["size"]!,
                kind == CutKind.Classic ? HtmlFigures.Set : null);
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var surface = root.GetComponent<TableSurface>();
            try
            {
                var rig = root.GetComponent<TableCameraRig>();
                SetReducedMotion(rig, c["reduced"] == null || (bool)c["reduced"]!);
                rig.Model.Restore((double)cam["z"]!, (double)cam["tx"]!, (double)cam["ty"]!);
                rig.Model.Tilted = false;
                surface.Lit = (bool)c["lit"]!;
                surface.TableLight = (float)c["light"]!;
                surface.FixedQuality = (double)c["quality"]!;
                surface.Show(glass, kind, cut.Pieces, cut.Panels);
                surface.SetFelts(((JArray)c["felts"]!).Select(f => new double4((double)f[0]!, (double)f[1]!,
                    (double)f[2]!, (double)f[3]!)));
                surface.GlassBoxOpen = (double)c["open"]!;
                surface.NetworkShine = c["shine"] != null ? (double)c["shine"]! : -1;
                surface.ActiveRing = c["active"] != null ? (int)c["active"]! : -1;
                surface.CompleteTime = c["complete"] != null ? (double)c["complete"]! : -1;
                foreach (var i in (JArray)c["placedLead"]!) surface.PlaceLead((int)i);
                if (c["placed"] is JArray placed)
                {
                    foreach (var i in placed) surface.Place((int)i);
                    // D13 · as encaixadas da captura já têm o chumbo da v10 fechado (HTML: gw10_chumbo, fe).
                    surface.SetV10Lead(placed.Select(i => (int)i));
                }
                surface.SetLoose(((JArray)c["loose"]!).Select(l => new LoosePiece((int)l[1]!,
                    new double2((double)l[2]!, (double)l[3]!), (double)l[4]!, (int)l[5]! == 1, (int)l[0]! == 1,
                    fade: ((JArray)l).Count > 6 ? (double)l[6]! : 1)));
                var camera = rig.Camera;
                camera.scene = root.scene;
                camera.targetTexture = rt;
                rig.Apply(rt.width, rt.height);
                surface.Apply();
                camera.Render();
                camera.targetTexture = null;

                var expected = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                expected.LoadImage(File.ReadAllBytes($"{dir}/{name}.png"));
                ArtComparison.AssertClose(expected, Read(rt), name, PiecesMaxMeanDifference, PiecesMinCloseFraction);
            }
            finally
            {
                surface.Release();
                rt.Release();
                Object.DestroyImmediate(rt);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetReducedMotion(TableCameraRig rig, bool reduced = true)
        {
            var so = new SerializedObject(rig);
            so.FindProperty("_reducedMotion").boolValue = reduced;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Texture2D Crop(Texture2D source, RectInt r)
        {
            var tex = new Texture2D(r.width, r.height, TextureFormat.RGBA32, false, true);
            tex.SetPixels(source.GetPixels(r.x, r.y, r.width, r.height));
            tex.Apply();
            return tex;
        }

        private static Texture2D Read(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }
    }
}
