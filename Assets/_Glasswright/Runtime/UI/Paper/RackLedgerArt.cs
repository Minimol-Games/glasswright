using System.Collections.Generic;
using Glasswright.Core.Glass;
using UnityEngine;
using UnityEngine.UIElements;

namespace Glasswright.UI.Paper
{
    /// <summary>
    /// E03 · os desenhos do registro da estante: a estante, as folhas em pé de cada baia, os riscos de contagem e o clipe da
    /// prancheta (HTML: drawShelf, tally e .clipb).
    /// </summary>
    internal static class RackLedgerArt
    {
        /// <summary>Riscos por grupo; o quinto corta os outros.</summary>
        internal const int MarksPerGroup = 5;

        // HTML: bw, e o chão da estante contado do alto da baia (H - 120 - 38).
        private const float FirstBay = 40;
        private const float BayWidth = 160;
        private const float BayStep = 166;

        // .gw-est__etiqueta: 156, e não os 132 do HTML, para o texto caber.
        private const float TagWidth = 156;
        private const float Floor = 612;

        private static readonly Color Frame = new Color32(58, 36, 20, 255);
        private static readonly Color Inside = new Color32(36, 22, 12, 255);
        private static readonly Color Post = new Color32(74, 47, 24, 255);
        private static readonly Color Drawer = new Color32(90, 56, 25, 255);
        private static readonly Color DarkLine = new Color32(43, 28, 17, 255);
        private static readonly Color Knob = new Color32(184, 138, 58, 255);
        private static readonly Color WoodTop = new Color32(122, 79, 40, 255);
        private static readonly Color WoodBottom = new Color32(90, 56, 25, 255);
        private static readonly Color Ink = new Color32(44, 61, 92, 255);
        private static readonly Color Brass = new Color32(226, 184, 102, 255);

        // HTML: #ffffff dos claros vira #ece6d6 e a ficha dos claros, #e4ddcb.
        private static readonly Color ClearSheet = new Color32(236, 230, 214, 255);
        private static readonly Color ClearChip = new Color32(228, 221, 203, 255);

        private static readonly Dictionary<string, int[]> SheetsOf = GroupSheets();

        /// <summary>As folhas da família, pelo índice.</summary>
        internal static IReadOnlyList<int> Sheets(string family) => SheetsOf[family];

        /// <summary>A cor da ficha da família (HTML: famCor).</summary>
        internal static Color ChipColor(string family) => family == "cl" ? ClearChip : GlassSheetArt.ColorOf(SheetsOf[family][0]);

        /// <summary>O móvel: a moldura, o fundo, as divisórias, as tábuas e as gavetas (900 × 770).</summary>
        internal static void DrawShelf(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            Rect(p, 10, 20, 880, 730, Frame);
            Rect(p, 24, 34, 852, 620, Inside);
            for (var i = 0; i < 5; i++) Rect(p, BayLeft(i) + BayWidth, 38, 6, 612, Post);
            Rect(p, 10, 676, 880, 74, Post);
            for (var i = 0; i < 5; i++)
            {
                var x = BayLeft(i);
                Rect(p, x, 686, 150, 50, Drawer);
                p.strokeColor = DarkLine;
                p.lineWidth = 1;
                p.Stroke();
                p.fillColor = Knob;
                p.BeginPath();
                p.Arc(new Vector2(x + 75, 711), 5, 0, 360);
                p.Fill();
            }
            Board(ctx, 20, 18);
            Board(ctx, 650, 26);
        }

        /// <summary>Onde começa cada baia.</summary>
        internal static float BayLeft(int index) => FirstBay + index * BayStep;

        /// <summary>As folhas em pé da baia e, tracejadas, as que ainda vêm.</summary>
        internal static void DrawBay(MeshGenerationContext ctx, RackRow row)
        {
            var p = ctx.painter2D;
            var sheets = SheetsOf[row.Family];
            var step = Step(row);
            for (var i = 0; i < row.Sheets; i++)
            {
                var sheet = sheets[i % sheets.Length];
                // HTML: a folha clara e lisa é branca; as outras têm a cor do catálogo.
                var color = row.Family == "cl" && i % sheets.Length == 0 ? ClearSheet : GlassSheetArt.ColorOf(sheet);
                float height = 380 + i * 53 % 120;
                float lean = 6 + i * 7 % 5;
                var x = 10 + i * step;
                var top = Floor - height;
                color.a = 0.9f;
                Shape(p, new Vector2(x, Floor), new Vector2(x + lean, top), new Vector2(x + lean + 34, top + 10), new Vector2(x + 34, Floor));
                p.fillColor = color;
                p.Fill();
                p.strokeColor = new Color(20 / 255f, 10 / 255f, 5 / 255f, 0.75f);
                p.lineWidth = 1.5f;
                p.Stroke();
                Shape(p, new Vector2(x + 4, Floor - 2), new Vector2(x + lean + 4, top + 4), new Vector2(x + lean + 12, top + 6), new Vector2(x + 12, Floor - 2));
                p.fillColor = new Color(1, 1, 1, 0.3f);
                p.Fill();
                Shape(p, new Vector2(x, Floor), new Vector2(x + lean, top), new Vector2(x + lean + 3, top + 1), new Vector2(x + 3, Floor));
                p.fillColor = new Color(1, 1, 1, 0.55f);
                p.Fill();
            }
            for (var i = 0; i < row.ComingSheets; i++)
            {
                var x = 10 + (row.Sheets + i) * step;
                Vector2 a = new Vector2(x, Floor), b = new Vector2(x + 7, Floor - 400), c = new Vector2(x + 41, Floor - 390), d = new Vector2(x + 34, Floor);
                Shape(p, a, b, c, d);
                p.fillColor = new Color(Brass.r, Brass.g, Brass.b, 0.02f);
                p.Fill();
                p.strokeColor = Brass;
                p.lineWidth = 1.5f;
                p.BeginPath();
                RecordCatalogueArt.Dashes(p, a, b, 5, 5);
                RecordCatalogueArt.Dashes(p, b, c, 5, 5);
                RecordCatalogueArt.Dashes(p, c, d, 5, 5);
                RecordCatalogueArt.Dashes(p, d, a, 5, 5);
                p.Stroke();
            }
            if (row.Empty == null) return;
            p.strokeColor = new Color(241 / 255f, 230 / 255f, 204 / 255f, 0.25f);
            p.lineWidth = 3;
            p.BeginPath();
            RecordCatalogueArt.Dashes(p, new Vector2(20, Floor - 4), new Vector2(BayWidth - 20, Floor - 4), 2, 6);
            p.Stroke();
        }

        /// <summary>Onde começa a etiqueta do que vem: logo depois das folhas, sem sair da baia (HTML: lx).</summary>
        internal static float TagLeft(RackRow row) => Mathf.Min(18 + row.Sheets * Step(row), BayWidth - TagWidth - 4);

        /// <summary>Um grupo de até cinco riscos, em 26 × 22 (HTML: tally, viewBox -3 0 34 30).</summary>
        internal static void DrawMarks(MeshGenerationContext ctx, int count)
        {
            var p = ctx.painter2D;
            const float k = 22 / 30f;
            Vector2 At(float x, float y) => new Vector2(13 + (x - 14) * k, y * k);
            p.strokeColor = Ink;
            p.lineWidth = 2.4f * k;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            for (var i = 0; i < Mathf.Min(count, MarksPerGroup - 1); i++)
            {
                float x = i * 7 + 2, y = 3 + i % 2;
                p.MoveTo(At(x, y));
                p.LineTo(At(x + 1.5f - i % 3, y + 24));
            }
            if (count == MarksPerGroup)
            {
                p.MoveTo(At(-2, 22));
                p.LineTo(At(28, 6));
            }
            p.Stroke();
        }

        /// <summary>O clipe de latão (HTML: .clipb:before e :after).</summary>
        internal static void DrawClip(MeshGenerationContext ctx)
        {
            var size = ctx.visualElement.layout.size;
            if (!(size.x > 0) || !(size.y > 0)) return;
            Color middle = Knob, bottom = new Color32(138, 100, 32, 255);
            Shade(ctx, 0, 0, size.x, size.y * 0.6f, Brass, middle);
            Shade(ctx, 0, size.y * 0.6f, size.x, size.y * 0.4f, middle, bottom);
        }

        // HTML: step. As folhas se apertam para caber na baia.
        private static float Step(RackRow row) =>
            Mathf.Min(13, (BayWidth - 52) / Mathf.Max(1, row.Sheets + row.ComingSheets - 1));

        private static void Board(MeshGenerationContext ctx, float y, float height) => Shade(ctx, 10, y, 880, height, WoodTop, WoodBottom);

        private static void Shade(MeshGenerationContext ctx, float x, float y, float width, float height, Color top, Color bottom)
        {
            var mesh = ctx.Allocate(4, 6);
            mesh.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = top });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x + width, y, Vertex.nearZ), tint = top });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x + width, y + height, Vertex.nearZ), tint = bottom });
            mesh.SetNextVertex(new Vertex { position = new Vector3(x, y + height, Vertex.nearZ), tint = bottom });
            foreach (var i in new ushort[] { 0, 1, 2, 0, 2, 3 }) mesh.SetNextIndex(i);
        }

        private static void Rect(Painter2D p, float x, float y, float width, float height, Color color)
        {
            Shape(p, new Vector2(x, y), new Vector2(x + width, y), new Vector2(x + width, y + height), new Vector2(x, y + height));
            p.fillColor = color;
            p.Fill();
        }

        private static void Shape(Painter2D p, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            p.BeginPath();
            p.MoveTo(a);
            p.LineTo(b);
            p.LineTo(c);
            p.LineTo(d);
            p.ClosePath();
        }

        private static Dictionary<string, int[]> GroupSheets()
        {
            var groups = new Dictionary<string, int[]>();
            foreach (var family in GlassSheets.RackFamilies)
            {
                var sheets = new List<int>();
                for (var i = 0; i < GlassSheets.Families.Count; i++)
                    if (GlassSheets.Families[i] == family) sheets.Add(i);
                groups[family] = sheets.ToArray();
            }
            return groups;
        }
    }
}
