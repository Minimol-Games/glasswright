using Glasswright.Core.Options;
using NUnit.Framework;

namespace Glasswright.Core.Tests.Options
{
    /// <summary>A08 · a marca do controle e o nome dos botões (HTML: mo, Ji e Z8).</summary>
    public sealed class PadButtonNamesTests
    {
        [TestCase("DualSenseGamepadHID HID Sony Interactive Entertainment Wireless Controller", PadFamily.PlayStation)]
        [TestCase("DualShock4GamepadHID", PadFamily.PlayStation)]
        [TestCase("Wireless Controller (Vendor: 054c Product: 09cc)", PadFamily.PlayStation)]
        [TestCase("SwitchProControllerHID HID Nintendo Pro Controller", PadFamily.Nintendo)]
        [TestCase("SwitchProControllerHID", PadFamily.Nintendo)]
        [TestCase("Joy-Con (L)", PadFamily.Nintendo)]
        [TestCase("XInputControllerWindows XInput", PadFamily.Xbox)]
        [TestCase("Xbox Wireless Controller (Vendor: 045e)", PadFamily.Xbox)]
        [TestCase("Gamepad", PadFamily.Xbox)]
        [TestCase("", PadFamily.Xbox)]
        [TestCase(null, PadFamily.Xbox)]
        public void FamilyOf_ReadsTheDeviceId(string id, PadFamily expected) =>
            Assert.AreEqual(expected, PadButtonNames.FamilyOf(id));

        [Test]
        public void Of_NamesTheButtonsOfEachFamily()
        {
            var xbox = new[] { "A", "B", "X", "Y", "LB", "RB", "LT", "RT", "\u2191" };
            string Names(PadFamily f) => string.Join(" ", System.Array.ConvertAll(xbox, b => PadButtonNames.Of(f, b)));
            Assert.AreEqual("A B X Y LB RB LT RT \u2191", Names(PadFamily.Xbox));
            Assert.AreEqual("\u2715 \u25CB \u25A1 \u25B3 L1 R1 L2 R2 \u2191", Names(PadFamily.PlayStation));
            Assert.AreEqual("B A Y X L R ZL ZR \u2191", Names(PadFamily.Nintendo));
        }
    }
}
