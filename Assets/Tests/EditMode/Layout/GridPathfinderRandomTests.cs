using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>
    /// AC-3 of shop-layout story 004: 400 shops with 5 to 70 pieces at random places. The seed is the number of the
    /// shop, so every run is the same.
    /// </summary>
    public class GridPathfinderRandomTests
    {
        private const int ShopsPerCase = 100;
        private const int DecorCost = 3;

        // Too wide for any strip to be free, so the way keeps one point for each cell.
        private const float NeverStraight = 100f;

        private static readonly string[] Items =
        {
            LayoutRig.Stool, LayoutRig.Lamp, LayoutRig.Bench, LayoutRig.Rug, LayoutRig.Mat, LayoutRig.Sign,
        };

        [TestCase(0)]
        [TestCase(100)]
        [TestCase(200)]
        [TestCase(300)]
        public void TryFindPath_RandomShops_AlwaysArrivesOnWalkableCellsTheCheapestWay(int firstSeed)
        {
            for (int seed = firstSeed; seed < firstSeed + ShopsPerCase; seed++) CheckShop(seed);
        }

        private static void CheckShop(int seed)
        {
            LayoutRig rig = CreateShop(new Random(seed));
            var first = new GridPathfinder(rig.Layout, rig.Tuning, rig.Log);
            var path = new List<Vector2>();
            var again = new List<Vector2>();
            Vector2[] places = Places(rig.Layout);
            foreach (Vector2 from in places)
            {
                foreach (Vector2 to in places)
                {
                    Assert.IsTrue(first.TryFindPath(from, to, path), $"Shop {seed}");

                    // A new one each time: nothing of an earlier search may stay behind in the used one.
                    var second = new GridPathfinder(rig.Layout, rig.Tuning, rig.Log);
                    Assert.IsTrue(second.TryFindPath(from, to, again), $"Shop {seed}");
                    Assert.AreEqual(to, path.Last(), $"Shop {seed}");
                    CollectionAssert.AreEqual(path, again, $"Shop {seed}");
                    PathProbe.AssertWalkable(rig.Layout, from, path);
                }
            }

            CheckCosts(rig, places, seed);
        }

        private static void CheckCosts(LayoutRig rig, Vector2[] places, int seed)
        {
            rig.Tuning.Value = LayoutRig.Numbers(decorPathCost: DecorCost, pathClearance: NeverStraight);
            var pathfinder = new GridPathfinder(rig.Layout, rig.Tuning, rig.Log);
            var path = new List<Vector2>();

            // Without the point in the alley, which has no cell.
            foreach (Vector2 from in places.Skip(1))
            {
                Cell start = rig.Layout.WorldToCell(from);
                int[] cheapest = PathProbe.CheapestCosts(rig.Layout, start, DecorCost);
                foreach (Vector2 to in places.Skip(1))
                {
                    pathfinder.TryFindPath(from, to, path);
                    Cell end = rig.Layout.WorldToCell(to);
                    Assert.AreEqual(
                        cheapest[end.X + end.Z * rig.Layout.Width],
                        PathProbe.CostOf(rig.Layout, start, path, DecorCost),
                        $"Shop {seed} from {from} to {to}");
                }
            }
        }

        private static LayoutRig CreateShop(Random random)
        {
            var rig = new LayoutRig();
            int count = random.Next(5, 71);
            for (int tries = 0; tries < 2000 && rig.Layout.Placed.Count < count; tries++)
            {
                string item = Items[random.Next(Items.Length)];
                var cell = new Cell(random.Next(rig.Layout.Width), random.Next(rig.Layout.Depth));
                var facing = (Facing)random.Next(4);
                if (rig.Layout.IsValid(item, cell, facing)) rig.Put(item, cell.X, cell.Z, facing);
            }

            Assert.GreaterOrEqual(rig.Layout.Placed.Count, 5);
            return rig;
        }

        // The point in the alley comes first.
        private static Vector2[] Places(IShopLayoutRead layout) =>
            new[]
            {
                layout.Anchors.AlleyPoint, layout.Anchors.Door, layout.Anchors.CounterSpot,
                new Vector2(-2.4f, 1.75f), new Vector2(-0.65f, 1.75f), new Vector2(1.1f, 1.75f),
                new Vector2(2.9f, 1.04f),
            }.Concat(layout.Anchors.QueueSpots).ToArray();
    }
}
