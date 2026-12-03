using System.IO;
using System.Linq;
using Glasswright.Bench.Table;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Glasswright.Editor.Tests
{
    /// <summary>
    /// D13 · o fundo da mesa (prefab Bench/Table: câmera, madeira, luz do tampo e tabuleiro) desenhado pela Unity
    /// contra o _desenharFundo do HTML em Tests/Golden/bench-table (960 × 540, pxr 0,5, tirado por
    /// Tools/extract/extract-bench-table.mjs). A paridade é por média: a madeira reduzida pelo drawImage do Chrome e
    /// amostrada pela Unity não dá exatamente os mesmos pixels.
    /// </summary>
    public sealed class TableSurfaceTests
    {
        private const string PrefabPath = "Assets/_Glasswright/Prefabs/Bench/Table.prefab";
        private const string GoldenDir = "Assets/_Glasswright/Tests/Golden/bench-table";

        // Com a madeira sem mipmap, como o padrão do canvas, a diferença fica perto de 0,5 nível e 98% dos pixels a
        // até 8 níveis em todas as câmeras.
        private const double MaxMeanDifference = 1.5;
        private const double MinCloseFraction = 0.95;

        private static JObject GoldenFile => Golden.File("bench-table");

        [TestCase("inicio")]
        [TestCase("casa")]
        [TestCase("perto")]
        [TestCase("longe-apagada")]
        public void Render_GoldenCamera_MatchesDesenharFundo(string name)
        {
            var c = ((JArray)GoldenFile["cases"]!).First(t => (string)t["name"]! == name);
            var cam = c["cam"]!;
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var rt = new RenderTexture(960, 540, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            try
            {
                var rig = root.GetComponent<TableCameraRig>();
                var surface = root.GetComponent<TableSurface>();
                rig.Model.Restore((double)cam["z"]!, (double)cam["tx"]!, (double)cam["ty"]!);
                rig.Model.Tilted = false; // o golden é o canvas do fundo, antes do transform da mesa 3D
                surface.Lit = (bool)c["lit"]!;
                surface.TableLight = 1;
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
