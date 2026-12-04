using Glasswright.Core.Bench.Rendering;
using Glasswright.Core.Tests.Support;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D13 · detalhes especiais do V01 e do V10 (HTML: Ve), contra Tests/Golden/window-details.json.</summary>
    public sealed class WindowDetailsTests
    {
        [TestCase("V01")]
        [TestCase("V10")]
        public void Draw_SpecialWindow_MakesTheSameCanvasCallsAsVe(string window)
        {
            var golden = Golden.File("window-details");
            var canvas = new RecordingArtCanvas();
            WindowDetails.Draw(canvas, HtmlWindows.Get(window), (double)golden["scale"]!);
            canvas.AssertMatches((JArray)golden["calls"]![window + "/details"]!, window);
        }

        [Test]
        public void Draw_OtherWindows_DrawNothing()
        {
            foreach (var id in HtmlWindows.Ids)
            {
                if (id == "V01" || id == "V10") continue;
                var canvas = new RecordingArtCanvas();
                WindowDetails.Draw(canvas, HtmlWindows.Get(id), 1);
                Assert.IsEmpty(canvas.Calls, id);
            }
        }

        [Test]
        public void Draw_BelowMinimumScale_DrawsNothing()
        {
            var canvas = new RecordingArtCanvas();
            WindowDetails.Draw(canvas, HtmlWindows.Get("V01"), .17);
            Assert.IsEmpty(canvas.Calls);
        }
    }
}
