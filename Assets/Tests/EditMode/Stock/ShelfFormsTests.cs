using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEditor;

namespace TapHoa.Tests.EditMode.Stock
{
    /// <summary>Where the goods stand on each kind of shelf: design/gdd/shelf-kinds.md.</summary>
    public class ShelfFormsTests
    {
        private const float Width = 1.2f;
        private const float Depth = 0.75f;

        private static ShelfKind[] Kinds() =>
            Enum.GetValues(typeof(ShelfKind)).Cast<ShelfKind>().Where(kind => kind != ShelfKind.Wood).ToArray();

        // AC-KIND-01: a shelf of any kind holds as many units as the rules say.
        [TestCaseSource(nameof(Kinds))]
        public void CapacityOf_EachKind_IsThatOfTheGame(ShelfKind kind)
        {
            var tuning = AssetDatabase.LoadAssetAtPath<ShelfTuningAsset>("Assets/TapHoa/Data/ShelfTuning.asset");
            Assert.AreEqual(tuning.Read().Capacity, ShelfForms.CapacityOf(kind));
        }

        // The goods stay on the two cells of the shelf, in both sizes, and no two stand in the same place.
        [Test]
        public void PlaceOf_EverySlot_IsOnTheShelfAndItsOwn(
            [ValueSource(nameof(Kinds))] ShelfKind kind, [Values(1.2f, 0.875f)] float width)
        {
            float depth = width < 1f ? 0.68f : Depth;
            Vector3[] all = Enumerable.Range(0, ShelfForms.CapacityOf(kind))
                .Select(i => ShelfForms.PlaceOf(kind, i, width, depth).Position).ToArray();

            foreach (Vector3 place in all)
            {
                Assert.LessOrEqual(MathF.Abs(place.X), width / 2f);
                Assert.LessOrEqual(MathF.Abs(place.Z), depth / 2f);
                Assert.That(place.Y, Is.InRange(0.1f, 1.3f));
            }

            for (int i = 1; i < all.Length; i++)
            {
                for (int j = 0; j < i; j++) Assert.Greater(Vector3.Distance(all[i], all[j]), 0.1f, $"{i} and {j}");
            }
        }

        [Test]
        public void PlaceOf_TheStandThatTurns_LooksOutward()
        {
            ShelfPlace first = ShelfForms.PlaceOf(ShelfKind.Carousel, 0, Width, Depth);
            ShelfPlace last = ShelfForms.PlaceOf(ShelfKind.Carousel, 5, Width, Depth);

            Assert.AreEqual((110f, -110f), (first.Turn, last.Turn));
            Assert.Less(first.Position.X, 0f);
            Assert.Greater(last.Position.X, 0f);
        }

        [Test]
        public void Wood_IsLeftToTheScene()
        {
            Assert.IsFalse(ShelfForms.Has(ShelfKind.Wood));
            Assert.AreEqual((0f, 1f, 0f), (
                ShelfForms.TopOf(ShelfKind.Wood).Rise, ShelfForms.TopOf(ShelfKind.Wood).Spread,
                ShelfForms.TopOf(ShelfKind.Wood).Back));
            Assert.Throws<ArgumentOutOfRangeException>(() => ShelfForms.PlaceOf(ShelfKind.Wood, 0, Width, Depth));
        }
    }
}
