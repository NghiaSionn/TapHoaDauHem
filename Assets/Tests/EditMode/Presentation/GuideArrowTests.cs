using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>Where the arrows stand: at the edge of the screen and inside the panel.</summary>
    public class GuideArrowTests
    {
        // The middle is at (420, 200), and an arrow may go 376 and 156 from it.
        private static readonly ScreenRect Safe = new ScreenRect(new Vector2(20f, 20f), new Vector2(820f, 380f));

        // The list goes from 88 to 360 dp.
        private static readonly ScreenRect List = new ScreenRect(new Vector2(0f, 88f), new Vector2(384f, 360f));

        // AC-GDE-16.
        [TestCase(1000f, 200f, 796f, 200f, 0f)]
        [TestCase(-900f, 200f, 44f, 200f, 180f)]
        [TestCase(420f, 900f, 420f, 356f, 90f)]
        [TestCase(420f, -900f, 420f, 44f, -90f)]
        [TestCase(1420f, 1200f, 576f, 356f, 45f)]
        [TestCase(797f, 200f, 796f, 200f, 0f)]
        public void Edge_TargetOutside_StandsAtTheEdgeAndPointsThere(float x, float y, float atX, float atY, float turn)
        {
            Assert.IsTrue(EdgeArrow.Place(new Vector2(x, y), false, Safe, 24f, out Vector2 place, out float degrees));
            Assert.AreEqual(atX, place.X, 0.01f);
            Assert.AreEqual(atY, place.Y, 0.01f);
            Assert.AreEqual(turn, degrees, 0.01f);
        }

        [Test]
        public void Edge_TargetInside_StaysOnIt()
        {
            var point = new Vector2(795f, 45f);
            Assert.IsFalse(EdgeArrow.Place(point, false, Safe, 24f, out Vector2 place, out _));
            Assert.AreEqual(point, place);
        }

        // Behind the camera a place on the screen is turned around.
        [Test]
        public void Edge_TargetBehindTheCamera_PointsTheOtherWay()
        {
            Assert.IsTrue(EdgeArrow.Place(new Vector2(520f, 200f), true, Safe, 24f, out Vector2 place, out float turn));
            Assert.AreEqual(44f, place.X, 0.01f);
            Assert.AreEqual(180f, turn, 0.01f);
            Assert.IsTrue(EdgeArrow.Place(new Vector2(420f, 200f), true, Safe, 24f, out place, out _));
            Assert.AreEqual(new Vector2(420f, 200f), place);
        }

        // AC-PNL-16. The tip is the lowest point of the hop, half an arrow under the middle.
        [Test]
        public void Panel_Cell_PointsDownIntoTheCell()
        {
            PanelArrow.Place(Cell(100f), false, List, 32f, 8f, out Vector2 place, out bool pointsUp);
            Assert.AreEqual(new Vector2(60f, 100f + 4f + 8f + 16f), place);
            Assert.IsFalse(pointsUp);
        }

        [Test]
        public void Panel_Tab_PointsUpFromBelow()
        {
            var tab = new ScreenRect(new Vector2(100f, 0f), new Vector2(200f, 56f));
            PanelArrow.Place(tab, true, List, 32f, 8f, out Vector2 place, out bool pointsUp);
            Assert.AreEqual(new Vector2(150f, 56f + 8f + 16f), place);
            Assert.IsTrue(pointsUp);
        }

        [Test]
        public void Panel_CellScrolledAway_WaitsAtTheEdgeOfTheList()
        {
            PanelArrow.Place(Cell(400f), false, List, 32f, 8f, out Vector2 below, out bool pointsUp);
            Assert.AreEqual(360f - 16f, below.Y, 0.01f);
            Assert.IsFalse(pointsUp);
            PanelArrow.Place(Cell(48f), false, List, 32f, 8f, out Vector2 partly, out pointsUp);
            Assert.AreEqual(88f + 8f + 16f, partly.Y, 0.01f);
            Assert.IsFalse(pointsUp, "Most of the cell is still there");
            PanelArrow.Place(Cell(-60f), false, List, 32f, 8f, out Vector2 above, out pointsUp);
            Assert.AreEqual(88f + 8f + 16f, above.Y, 0.01f);
            Assert.IsTrue(pointsUp);
        }

        [Test]
        public void Bob_OneHop_GoesUpAndComesBack()
        {
            Assert.AreEqual(0f, GuideMotion.Bob(8f, 0.8f, 80), 0.001f);
            Assert.AreEqual(8f, GuideMotion.Bob(8f, 0.8f, 80.4), 0.001f);
            Assert.AreEqual(5.657f, GuideMotion.Bob(8f, 0.8f, 80.2), 0.001f);
            for (double time = 0; time < 3; time += 0.013) Assert.GreaterOrEqual(GuideMotion.Bob(8f, 0.8f, time), 0f);
        }

        [Test]
        public void IsBehind_CameraLooksForward_OnlyWhatIsBehindIt()
        {
            var pose = new CameraPose(Vector2.Zero, 6.6f, 50f, 0f, 60f);
            Assert.IsFalse(CameraMath.IsBehind(pose, new Vector2(0f, 5f), 0f));
            Assert.IsFalse(CameraMath.IsBehind(pose, new Vector2(3f, -5f), 0f), "Still under what it looks at");
            Assert.IsTrue(CameraMath.IsBehind(pose, new Vector2(0f, -9f), 0f));
            Assert.IsTrue(CameraMath.IsBehind(pose, new Vector2(0f, -1f), 6.6f));
        }

        private static ScreenRect Cell(float top) =>
            new ScreenRect(new Vector2(8f, top), new Vector2(112f, top + 112f));
    }
}
