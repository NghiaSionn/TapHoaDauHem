using System;
using NUnit.Framework;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>AC-HUD-01 in design/gdd/camera-hud.md, plus the edges of each range.</summary>
    public class MoneyFormatTests
    {
        private const int LongestText = 7;

        [TestCase(0, "0k")]
        [TestCase(60, "60k")]
        [TestCase(999, "999k")]
        [TestCase(1_000, "1tr")]
        [TestCase(1_099, "1tr")]
        [TestCase(1_100, "1,1tr")]
        [TestCase(1_250, "1,2tr")]
        [TestCase(1_999, "1,9tr")]
        [TestCase(2_000, "2tr")]
        [TestCase(100_000, "100tr")]
        [TestCase(999_999, "999,9tr")]
        [TestCase(1_000_000, "1 tỷ")]
        [TestCase(9_999_999, "9,9 tỷ")]
        public void Write_AmountInRange_MatchesGdd(int thousands, string expected)
        {
            var buffer = new char[LongestText];

            int length = MoneyFormat.Write(thousands, buffer, 0);

            Assert.AreEqual(expected, new string(buffer, 0, length));
        }

        [Test]
        public void Write_WithStart_KeepsEarlierCharacters()
        {
            var buffer = new char[LongestText + 1];
            buffer[0] = '+';

            int length = MoneyFormat.Write(15, buffer, 1);

            Assert.AreEqual(3, length);
            Assert.AreEqual("+15k", new string(buffer, 0, 1 + length));
        }

        [Test]
        public void Write_NegativeAmount_Throws()
        {
            var buffer = new char[LongestText];

            Assert.Throws<ArgumentOutOfRangeException>(() => MoneyFormat.Write(-1, buffer, 0));
        }
    }
}
