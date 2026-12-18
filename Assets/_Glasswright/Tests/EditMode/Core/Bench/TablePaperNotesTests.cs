using Glasswright.Core.Bench.Table;
using NUnit.Framework;
using Unity.Mathematics;

namespace Glasswright.Core.Tests.Bench
{
    /// <summary>D11 · os papeizinhos soltos (HTML: ftx_papelzinho): x entre 220 e 1700, somem no tempo dado.</summary>
    public sealed class TablePaperNotesTests
    {
        [Test]
        public void Push_ClampsXBetween220And1700_AndKeepsY()
        {
            var n = new TablePaperNotes();
            n.Push("a", new double2(10, 300), 2);
            n.Push("b", new double2(1900, 40), 2);
            Assert.AreEqual(new double2(220, 300), n.Shown[0].At);
            Assert.AreEqual(new double2(1700, 40), n.Shown[1].At);
        }

        [Test]
        public void Advance_RemovesEachNoteWhenItsTimeIsUp()
        {
            var n = new TablePaperNotes();
            n.Push("curto", new double2(500, 500), 1);
            n.Push("longo", new double2(500, 500), 3);
            n.Advance(.9);
            Assert.AreEqual(2, n.Shown.Count);
            n.Advance(.2);
            Assert.AreEqual(1, n.Shown.Count);
            Assert.AreEqual("longo", n.Shown[0].Text);
            n.Advance(2);
            Assert.IsEmpty(n.Shown);
        }

        [Test]
        public void Push_EmptyText_AddsNothing()
        {
            var n = new TablePaperNotes();
            n.Push("", new double2(500, 500), 1);
            Assert.IsEmpty(n.Shown);
        }
    }
}
