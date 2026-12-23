using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Control
{
    /// <summary>
    /// Shopkeeper-control story 002: a circle on the map of tier 1. The distance to the walls is measured over the
    /// whole grid, not in the way the code does it.
    /// </summary>
    public class GridBodyTests
    {
        private const float Radius = 0.3f;
        private const float Speed = 3.6f;
        private const float Tolerance = 0.0001f;

        // The fronts of the counter and of the three shelves.
        private const float CounterNear = -2f;
        private const float ShelvesNear = 2.5f;

        private LayoutRig _rig;
        private FakeLog _log;
        private GridBody _body;

        [SetUp]
        public void SetUp() => Use(null);

        // AC-1

        [Test]
        public void Move_RandomSteps_NeverComesTooCloseToAWallAndReachesEveryCell()
        {
            var random = new Random(1);
            var reached = new HashSet<Cell>();
            Vector2 position = _rig.Layout.Anchors.CounterSpot;
            Vector2 direction = Vector2.UnitX;
            for (int i = 0; i < 100_000; i++)
            {
                if (i % 12 == 0) direction = Direction(random);
                position = _body.Move(position, direction * (0.5f * (float)random.NextDouble()), Radius);
                reached.Add(_rig.Layout.WorldToCell(position));

                float distance = DistanceToWall(position);
                if (distance < Radius - Tolerance) Assert.Fail($"Step {i}: {distance} m from a wall at {position}");
            }

            Assert.AreEqual(105, reached.Count);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void Move_StraightIntoTheCounter_StopsAtItsEdge()
        {
            Vector2 position = _rig.Layout.Anchors.CounterSpot;
            for (int i = 0; i < 150; i++)
            {
                position = _body.Move(position, new Vector2(0f, Speed / 30f), Radius);
                Assert.GreaterOrEqual(DistanceToWall(position), Radius - Tolerance);
            }

            Assert.AreEqual(CounterNear - Radius, position.Y, Tolerance);
            Assert.AreEqual(-1.2f, position.X, Tolerance);
        }

        // AC-2

        [TestCase(1f / 60f, 1)]
        [TestCase(1f / 60f, -1)]
        [TestCase(1f / 30f, 1)]
        [TestCase(1f / 30f, -1)]
        [TestCase(0.1f, 1)]
        [TestCase(0.1f, -1)]
        public void Move_DiagonallyIntoTheShelves_SlidesPastEveryJoint(float dt, int side)
        {
            const float Left = -2.9f, Right = 1.5f;
            var position = new Vector2(side > 0 ? Left : Right, ShelvesNear - Radius);
            Vector2 delta = Vector2.Normalize(new Vector2(side, 1f)) * (Speed * dt);
            int frames = 0;
            while (position.X >= Left && position.X <= Right)
            {
                Vector2 next = _body.Move(position, delta, Radius);
                float speed = (next.X - position.X) * side / dt;
                Assert.GreaterOrEqual(speed, 0.6f * Speed, $"At {position}");
                position = next;
                frames++;
            }

            Assert.Greater(frames, 10);
        }

        // AC-3

        [TestCase(0.2f)]
        [TestCase(0.3f)]
        [TestCase(0.35f)]
        public void Move_FromAnywhere_EndsOnAFreePlace(float radius)
        {
            var random = new Random(2);
            for (int i = 0; i < 20_000; i++)
            {
                var from = new Vector2(
                    -6f + 16f * (float)random.NextDouble(), -5.5f + 11f * (float)random.NextDouble());
                Vector2 delta = i % 2 == 0 ? Vector2.Zero : Direction(random) * 0.36f;

                Vector2 end = _body.Move(from, delta, radius);

                float distance = DistanceToWall(end);
                if (!(distance >= radius - Tolerance)) Assert.Fail($"From {from} by {delta}: {end}, {distance} m");
            }
        }

        [Test]
        public void Move_StartInsideTheCounter_GoesToTheNearestCellWithOneWarning()
        {
            Vector2 end = _body.Move(new Vector2(-1f, -1.9f), Vector2.Zero, Radius);

            Assert.AreEqual(1, _log.Warnings.Count);
            StringAssert.Contains("inside a wall", _log.Warnings[0]);
            Assert.AreEqual(new Vector2(-1.375f, -2.375f), end);
        }

        [Test]
        public void Move_StartTooCloseWithoutMoving_IsPushedOutWithoutAWarning()
        {
            Vector2 end = _body.Move(new Vector2(-1f, CounterNear - 0.1f), Vector2.Zero, Radius);

            Assert.AreEqual(CounterNear - Radius, end.Y, Tolerance);
            Assert.IsEmpty(_log.Warnings);
        }

        [Test]
        public void Move_FreePlaceWithoutMoving_ChangesNothing()
        {
            Vector2 start = _rig.Layout.Anchors.CounterSpot;

            Assert.AreEqual(start, _body.Move(start, Vector2.Zero, Radius));
        }

        [Test]
        public void Move_IntoAPocketNarrowerThanTheBody_KeepsTheLastFreePlace()
        {
            Use(MapSamples.Room("XXX", "XLX", "LLL"));
            Vector2 start = _rig.Layout.CellCenter(new Cell(1, 0));

            Vector2 end = _body.Move(start, new Vector2(0f, 3f), 0.35f);

            Assert.GreaterOrEqual(DistanceToWall(end), 0.35f - Tolerance);
            Assert.AreEqual(1.5f * ShopMap.CellSize, end.X, 0.03f);
            Assert.AreEqual(2f * ShopMap.CellSize - 0.35f, end.Y, 0.01f);
        }

        // The way between the counter and the computer desk is one cell wide.
        [TestCase(-3.2f)]
        [TestCase(-2.875f)]
        [TestCase(-2.55f)]
        public void Move_PastTheComputerDesk_GetsToTheComputerSpot(float x)
        {
            Use(MapSamples.Tier1());
            var place = new Vector2(x, -0.9f);
            for (int i = 0; i < 60; i++)
            {
                Vector2 way = new Vector2(-2.6f, -2.6f) - place;
                place = _body.Move(place, Vector2.Normalize(new Vector2(way.X * 0.3f, way.Y)) * 0.06f, 0.3f);
            }

            Assert.Less(Vector2.Distance(new Vector2(-2.6f, -2.6f), place), 0.55f);
        }

        [Test]
        public void NearestFree_AisleOnly_SkipsTheFloor()
        {
            Use(MapSamples.Room("SSSL"));
            var from = new Vector2(0.4f, 0.4f);

            Assert.AreEqual(_rig.Layout.CellCenter(new Cell(0, 0)), _body.NearestFree(from, false));
            Assert.AreEqual(_rig.Layout.CellCenter(new Cell(3, 0)), _body.NearestFree(from, true));
        }

        [Test]
        public void NearestFree_BeforeLoading_ReturnsThePoint()
        {
            var body = new GridBody(new LayoutRig(isLoaded: false).Layout, _log);

            Assert.AreEqual(Vector2.One, body.NearestFree(Vector2.One, false));
        }

        // AC-4

        [Test]
        public void Move_ThroughTheAlley_StopsAtItsEndAndSlidesAlongIt()
        {
            var kinds = new HashSet<CellKind>();
            Vector2 position = _rig.Layout.Anchors.Door;
            for (int i = 0; i < 60; i++)
            {
                position = _body.Move(position, new Vector2(Speed / 30f, 0f), Radius);
                kinds.Add(_rig.Layout.KindAt(_rig.Layout.WorldToCell(position)));
            }

            Assert.IsTrue(kinds.Contains(CellKind.Alley));
            Assert.AreEqual(8f - Radius, position.X, Tolerance);

            Vector2 before = position;
            position = _body.Move(position, new Vector2(0.1f, 0.1f), Radius);
            Assert.AreEqual(before.Y + 0.1f, position.Y, Tolerance);
            Assert.AreEqual(8f - Radius, position.X, Tolerance);
        }

        [Test]
        public void Move_ThroughDecor_IsNotSlowedDown()
        {
            Vector2 start = _rig.Layout.CellCenter(new Cell(5, 4));
            _rig.Put(LayoutRig.Stool, 6, 4);
            var delta = new Vector2(Speed / 30f, 0f);
            Vector2 position = start;
            for (int i = 0; i < 15; i++) position = _body.Move(position, delta, Radius);

            Assert.AreEqual(start.X + 15 * delta.X, position.X, 0.001f);
            Assert.AreEqual(start.Y, position.Y);
        }

        [Test]
        public void Move_ManySteps_AllocatesNothing()
        {
            Vector2 position = _rig.Layout.Anchors.CounterSpot;
            var delta = new Vector2(0.09f, 0.08f);
            Assert.That(
                () =>
                {
                    for (int i = 0; i < 100_000; i++)
                    {
                        if (i % 40 == 0) delta = new Vector2(-delta.Y, delta.X);
                        position = _body.Move(position, delta, Radius);
                    }
                },
                Is.Not.AllocatingGCMemory());
        }

        private void Use(ShopMapSource source)
        {
            _rig = new LayoutRig(source);
            _log = new FakeLog();
            _body = new GridBody(_rig.Layout, _log);
        }

        private static Vector2 Direction(Random random)
        {
            float angle = 2f * MathF.PI * (float)random.NextDouble();
            return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }

        private float DistanceToWall(Vector2 point)
        {
            float nearest = float.PositiveInfinity;
            for (int z = -1; z <= _rig.Layout.Depth; z++)
            {
                for (int x = -1; x <= _rig.Layout.Width; x++)
                {
                    var cell = new Cell(x, z);
                    if (_rig.Layout.KindAt(cell).IsWalkable()) continue;

                    Vector2 fromCenter = Vector2.Abs(point - _rig.Layout.CellCenter(cell));
                    Vector2 outside = Vector2.Max(fromCenter - new Vector2(ShopMap.CellSize / 2f), Vector2.Zero);
                    nearest = MathF.Min(nearest, outside.Length());
                }
            }

            // Off the grid everything is a wall.
            return _rig.Layout.KindAt(_rig.Layout.WorldToCell(point)).IsWalkable() ? nearest : 0f;
        }
    }
}
