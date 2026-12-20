using System;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.App
{
    /// <summary>AC-1 and AC-2 of app-shell story 004: exact numbers and unreadable JSON.</summary>
    public class JsonUtilityJsonTests
    {
        [TestCase(0.1)]
        [TestCase(100000.033333333)]
        [TestCase(0.0)]
        [TestCase(-100000.033333333)]
        [TestCase(1.0 / 3.0)]
        public void TryRead_WrittenDouble_ReturnsSameBits(double value)
        {
            IJson json = new JsonUtilityJson();

            bool read = json.TryRead(json.Write(new Sample { real = value }), out Sample result);

            Assert.IsTrue(read);
            Assert.AreEqual(BitConverter.DoubleToInt64Bits(value), BitConverter.DoubleToInt64Bits(result.real));
        }

        // 2^53 + 1 is the first whole number a double cannot hold.
        [TestCase((1L << 53) + 1)]
        [TestCase(long.MaxValue)]
        [TestCase(long.MinValue)]
        public void TryRead_WrittenLong_ReturnsSameValue(long value)
        {
            IJson json = new JsonUtilityJson();

            bool read = json.TryRead(json.Write(new Sample { whole = value }), out Sample result);

            Assert.IsTrue(read);
            Assert.AreEqual(value, result.whole);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("null")]
        [TestCase("{\"v\":1")]
        [TestCase("abc")]
        public void TryRead_UnreadableText_ReturnsFalse(string text)
        {
            IJson json = new JsonUtilityJson();

            bool read = json.TryRead(text, out Sample _);

            Assert.IsFalse(read);
        }

        [Test]
        public void TryRead_EmptyObject_ReturnsTrueWithVersionZero()
        {
            IJson json = new JsonUtilityJson();

            bool read = json.TryRead("{}", out Sample result);

            Assert.IsTrue(read);
            Assert.AreEqual(0, result.v);
        }

        // JsonUtility fills v, so the compiler sees no assignment.
#pragma warning disable 0649
        [Serializable]
        private sealed class Sample
        {
            public int v;
            public double real;
            public long whole;
        }
#pragma warning restore 0649
    }
}
