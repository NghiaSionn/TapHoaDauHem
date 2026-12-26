using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>decorate-mode stories 001 and 002: what is under the finger, the slots, the two buttons, the footprint.</summary>
    public class DecorScreenTests
    {
        // Picking a piece

        // Frames of 20 x 20 that count as 48 x 48.
        [TestCase(new[] { 1 }, 100f, 0)]
        [TestCase(new[] { 1 }, 24f, 1)]
        [TestCase(new[] { 1 }, 25f, 0)]
        [TestCase(new[] { 1, 2 }, 15f, 1)]
        [TestCase(new[] { 1, 2 }, 25f, 2)]
        [TestCase(new[] { 2, 1 }, 25f, 2)]
        [TestCase(new[] { 1, 2 }, 20f, 1)]
        [TestCase(new[] { 2, 1 }, 20f, 1)]
        public void Pick_StandingPieces40Apart_FindsTheNearestThenTheLowest(int[] order, float x, int expected)
        {
            List<DecorHitArea> areas = order.Select(id => Area(id, (id - 1) * 40f, 0f, isStanding: true)).ToList();

            Assert.AreEqual(expected, DecorPicker.Pick(areas, new Vector2(x, 0f), 48f));
        }

        [Test]
        public void Pick_RugWithTheNearerMiddle_StillFindsTheStandingPiece()
        {
            var areas = new List<DecorHitArea> { Area(1, 0f, 0f, false), Area(2, 20f, 0f, true), Area(3, 1f, 0f, false) };

            Assert.AreEqual(2, DecorPicker.Pick(areas, Vector2.Zero, 48f));
            areas.Reverse();
            Assert.AreEqual(2, DecorPicker.Pick(areas, Vector2.Zero, 48f));
        }

        [Test]
        public void Pick_BigPiece_KeepsItsOwnSize()
        {
            var areas = new List<DecorHitArea> { new DecorHitArea(1, true, new Vector2(0f, 0f), new Vector2(100f, 10f)) };

            Assert.AreEqual(1, DecorPicker.Pick(areas, new Vector2(99f, 5f), 48f));
            Assert.AreEqual(1, DecorPicker.Pick(areas, new Vector2(50f, 29f), 48f));
            Assert.AreEqual(0, DecorPicker.Pick(areas, new Vector2(50f, 30f), 48f));
        }

        // The tray

        [Test]
        public void Build_MixedTray_GroupsByItemInTheOrderTheyCame()
        {
            ShopLayout shop = new LayoutRig().Layout;
            foreach (string id in new[] { LayoutRig.Rug, LayoutRig.Stool, LayoutRig.Rug, LayoutRig.Lamp, LayoutRig.Rug })
            {
                shop.AddToTray(id, 10);
            }

            var slots = new List<TrayGroup>();
            TrayGroups.Build(shop.Tray, slots);
            TrayGroups.Build(shop.Tray, slots);

            CollectionAssert.AreEqual(
                new[] { "decor_rug 3", "decor_stool 1", "decor_lamp 1" }, slots.Select(s => $"{s.DecorId} {s.Count}"));
            Assert.AreEqual(1, TrayGroups.Find(slots, LayoutRig.Stool));
            Assert.AreEqual(-1, TrayGroups.Find(slots, LayoutRig.Bench));
        }

        [Test]
        public void Places_OnAPhoneWithAnInset_FollowTheSafeArea()
        {
            DecorScreenLayout places = CreatePlaces(new FakeScreen
            {
                PixelsPerDp = 2f, SizePixels = new Vector2(1280f, 720f), SafeBottomPixels = 40f,
            });

            Assert.AreEqual(264f, places.TrayTop);
            Assert.AreEqual(new Vector2(104f, 152f), places.SlotCenter(0, 0f));
            Assert.AreEqual(new Vector2(252f, 152f), places.SlotCenter(1, 10f));
            Assert.AreEqual(new Vector2(1112f, 552f), places.Exit.Min);
            Assert.AreEqual(new Vector2(1240f, 680f), places.Exit.Max);
            Assert.AreEqual(new Vector2(960f, 552f), places.Paint.Min);
            Assert.AreEqual(DragZone.Blocked, places.ZoneAt(new Vector2(1000f, 600f)));
        }

        // Down to the lower edge, also under the safe area.
        [TestCase(300f, 0f, DragZone.Tray)]
        [TestCase(300f, 264f, DragZone.Tray)]
        [TestCase(300f, 265f, DragZone.Floor)]
        [TestCase(1200f, 600f, DragZone.Blocked)]
        [TestCase(1100f, 600f, DragZone.Floor)]
        public void ZoneAt_EachPlace_IsWhatIsDrawnThere(float x, float y, DragZone zone)
        {
            DecorScreenLayout places = CreatePlaces(new FakeScreen
            {
                PixelsPerDp = 2f, SizePixels = new Vector2(1280f, 720f), SafeBottomPixels = 40f,
            });

            Assert.AreEqual(zone, places.ZoneAt(new Vector2(x, y)));
        }

        [TestCase(52f, 56f, "decor_rug")]
        [TestCase(52f, 91f, "decor_rug")]
        [TestCase(52f, 93f, null)]
        [TestCase(94f, 56f, null)]
        [TestCase(136f, 56f, "decor_stool")]
        [TestCase(220f, 56f, null)]
        public void SlotAt_EachPlace_IsTheRoundSlotThere(float x, float y, string expected)
        {
            ShopLayout shop = new LayoutRig().Layout;
            shop.AddToTray(LayoutRig.Rug, 10);
            shop.AddToTray(LayoutRig.Stool, 10);
            var slots = new List<TrayGroup>();
            TrayGroups.Build(shop.Tray, slots);
            DecorScreenLayout places = CreatePlaces(new FakeScreen { SizePixels = new Vector2(640f, 360f) });

            Assert.AreEqual(expected, places.SlotAt(new Vector2(x, y), slots, 0f));
        }

        // The two buttons: design/gdd/decorate-mode.md, button_place

        [Test]
        public void Place_WithRoomAbove_IsOverThePiece()
        {
            Place(Item(300f, 200f, 240f), out Vector2 rotate, out Vector2 stow);

            Assert.AreEqual(new Vector2(264f, 284f), rotate);
            Assert.AreEqual(new Vector2(336f, 284f), stow);
        }

        // AC-DEC-25: the exit button is in the way above.
        [Test]
        public void Place_NextToTheExitButton_IsUnderThePiece()
        {
            Place(Item(590f, 210f, 250f), out Vector2 rotate, out Vector2 stow);

            // 590 + 36 + 24 is over the edge, so there is no room under it either: it is pushed to the left.
            Assert.AreEqual(new Vector2(544f, 166f), rotate);
            Assert.AreEqual(new Vector2(616f, 166f), stow);
        }

        [Test]
        public void Place_UnderTheMoneyPill_StaysOutOfIt()
        {
            Place(Item(70f, 230f, 260f), out Vector2 rotate, out Vector2 stow);

            Assert.AreEqual(new Vector2(34f, 186f), rotate);
            Assert.AreEqual(new Vector2(106f, 186f), stow);
        }

        // Every place of the screen that a piece can have.
        [Test]
        public void Place_AnyPiece_NeverCoversATrayButtonOrEdge()
        {
            var safe = new ScreenRect(Vector2.Zero, new Vector2(640f, 360f));
            for (float x = 0f; x <= 640f; x += 10f)
            {
                for (float y = 112f; y <= 340f; y += 6f)
                {
                    foreach (float height in new[] { 10f, 40f, 90f })
                    {
                        Place(Item(x, y, y + height), out Vector2 rotate, out Vector2 stow);
                        var both = new ScreenRect(rotate - new Vector2(24f), stow + new Vector2(24f));
                        string place = $"piece ({x}, {y}) of {height}: buttons {both.Min} to {both.Max}";

                        Assert.IsTrue(safe.Contains(both.Min) && safe.Contains(both.Max), place);
                        Assert.AreEqual(72f, stow.X - rotate.X, 0.001f, place);
                        foreach (ScreenRect wall in Walls())
                        {
                            Assert.IsFalse(
                                both.Min.X < wall.Max.X && both.Max.X > wall.Min.X && both.Min.Y < wall.Max.Y
                                    && both.Max.Y > wall.Min.Y,
                                place);
                        }
                    }
                }
            }
        }

        // The footprint

        [TestCase(Facing.Deg0, 1, 2)]
        [TestCase(Facing.Deg90, 2, 1)]
        [TestCase(Facing.Deg180, 1, 2)]
        [TestCase(Facing.Deg270, 2, 1)]
        public void Footprint_Bench_FollowsTheTurn(Facing facing, int width, int depth)
        {
            LayoutRig.Catalog().TryGetDecor(LayoutRig.Bench, out DecorDef bench);
            ShopLayout shop = new LayoutRig().Layout;

            Assert.AreEqual((width, depth), DecorFootprint.Size(bench, facing));
            Vector2 middle = DecorFootprint.Center(shop, bench, new Cell(4, 4), facing);
            Vector2 last = shop.CellCenter(new Cell(4 + width - 1, 4 + depth - 1));
            Assert.Less(Vector2.Distance((shop.CellCenter(new Cell(4, 4)) + last) / 2f, middle), 0.0001f);
        }

        private static DecorHitArea Area(int id, float x, float y, bool isStanding) =>
            new DecorHitArea(id, isStanding, new Vector2(x - 10f, y - 10f), new Vector2(x + 10f, y + 10f));

        private static DecorScreenLayout CreatePlaces(FakeScreen screen) => new DecorScreenLayout(
            screen, new FakeTuned<DecorateTuning>(DecorRig.Numbers()),
            new FakeTuned<SharedTuning>(LayoutRig.Numbers()));

        // The tray, the exit button and the money pill on a screen of 640 x 360 dp.
        private static List<ScreenRect> Walls() => new List<ScreenRect>
        {
            new ScreenRect(Vector2.Zero, new Vector2(640f, 112f)),
            new ScreenRect(new Vector2(556f, 276f), new Vector2(620f, 340f)),
            new ScreenRect(new Vector2(16f, 300f), new Vector2(136f, 344f)),
        };

        private static ScreenRect Item(float x, float bottom, float top) =>
            new ScreenRect(new Vector2(x - 15f, bottom), new Vector2(x + 15f, top));

        private static void Place(ScreenRect item, out Vector2 rotate, out Vector2 stow) => DecorButtonLayout.Place(
            item, new ScreenRect(Vector2.Zero, new Vector2(640f, 360f)), Walls(), out rotate, out stow);
    }
}
