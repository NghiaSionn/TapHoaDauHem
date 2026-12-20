using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.App
{
    /// <summary>AC-1 and AC-2 of app-shell story 003: repeatable sequences and value ranges.</summary>
    public class RandomTests
    {
        private const int Seed = 12345;
        private const int OtherSeed = 54321;
        private const int SequenceLength = 1_000;
        private const int Next01Draws = 10_000;

        [TestCase(Seed)]
        [TestCase(0)]
        [TestCase(-Seed)]
        public void Next01_SameSeed_ReturnsSameSequence(int seed)
        {
            float[] first = DrawNext01(new SeededRandom(seed));
            float[] second = DrawNext01(new SeededRandom(seed));

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Next01_DifferentSeed_ReturnsDifferentSequence()
        {
            float[] first = DrawNext01(new SeededRandom(Seed));
            float[] second = DrawNext01(new SeededRandom(OtherSeed));

            CollectionAssert.AreNotEqual(first, second);
        }

        [Test]
        public void Next01_InterleavedDraws_KeepEachSequence()
        {
            float[] expected = DrawNext01(new SeededRandom(Seed));
            float[] expectedOther = DrawNext01(new SeededRandom(OtherSeed));
            IRandom first = new SeededRandom(Seed);
            IRandom second = new SeededRandom(Seed);
            IRandom other = new SeededRandom(OtherSeed);
            var firstDrawn = new float[SequenceLength];
            var secondDrawn = new float[SequenceLength];
            var otherDrawn = new float[SequenceLength];

            for (int i = 0; i < SequenceLength; i++)
            {
                firstDrawn[i] = first.Next01();
                otherDrawn[i] = other.Next01();
                secondDrawn[i] = second.Next01();
            }

            CollectionAssert.AreEqual(expected, firstDrawn);
            CollectionAssert.AreEqual(expected, secondDrawn);
            CollectionAssert.AreEqual(expectedOther, otherDrawn);
        }

        [Test]
        public void Next01AndRange_MixedWithSameSeed_ReturnSameSequence()
        {
            float[] first = DrawMixed(new SeededRandom(Seed));
            float[] second = DrawMixed(new SeededRandom(Seed));

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Next01_ManyDraws_StaysFromZeroToBelowOne()
        {
            IRandom random = new SeededRandom(Seed);

            float[] drawn = Enumerable.Range(0, Next01Draws).Select(_ => random.Next01()).ToArray();

            Assert.GreaterOrEqual(drawn.Min(), 0f);
            Assert.Less(drawn.Max(), 1f);
        }

        [TestCase(2, 5, new[] { 2, 3, 4 })]
        [TestCase(5, 6, new[] { 5 })]
        [TestCase(-3, 0, new[] { -3, -2, -1 })]
        public void Range_ManyDraws_ReturnsEveryValueFromMinToBelowMax(int min, int max, int[] expected)
        {
            IRandom random = new SeededRandom(Seed);

            int[] drawn = Enumerable.Range(0, SequenceLength).Select(_ => random.Range(min, max)).ToArray();

            CollectionAssert.AreEquivalent(expected, drawn.Distinct());
        }

        // The largest double below 1, then the largest value System.Random can return. A plain cast gives 1 for both.
        [TestCase(0.99999999999999989)]
        [TestCase((int.MaxValue - 1) * (1.0 / int.MaxValue))]
        public void ToFloatBelowOne_LargestSource_StaysBelowOne(double value)
        {
            float result = SeededRandom.ToFloatBelowOne(value);

            Assert.Less(result, 1f);
        }

        private static float[] DrawNext01(IRandom random) =>
            Enumerable.Range(0, SequenceLength).Select(_ => random.Next01()).ToArray();

        private static float[] DrawMixed(IRandom random) =>
            Enumerable.Range(0, SequenceLength)
                .Select(i => i % 3 == 0 ? random.Range(-100, 100) : random.Next01())
                .ToArray();
    }
}
