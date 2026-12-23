using NUnit.Framework;
using TapHoa.Logic.Core;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.EditMode.Cameras
{
    /// <summary>AC-1 to AC-3 of camera story 001: the formulas of the camera.</summary>
    public class CameraMathTests
    {
        private const float Tray = 112f;
        private const float Wide = 16f / 9f;

        // AC-1

        [TestCase(1f, 0.5f, 1f, 0.5f)]
        [TestCase(6.5f, -3.2f, 5f, -2.8f)]
        [TestCase(-3f, 2.2f, -2f, 1.8f)]
        public void Play_AnyPlace_LooksAtTheNearestPointOfTheFrame(float x, float z, float focusX, float focusZ)
        {
            CameraPose pose = CameraMath.Play(
                new NVector2(x, z), CameraSamples.Frame, CameraSamples.Numbers(), 60f);

            Assert.AreEqual(focusX, pose.Floor.X, 0.0001f);
            Assert.AreEqual(focusZ - 5.4f, pose.Floor.Y, 0.0001f);
            Assert.AreEqual(6.6f, pose.Height);
            Assert.AreEqual(50f, pose.PitchDegrees);
            Assert.AreEqual(0f, pose.YawDegrees);
            Assert.AreEqual(60f, pose.VerticalFov);
        }

        // AC-2

        [TestCase(4f / 3f, 75.2f)]
        [TestCase(16f / 9f, 60f)]
        [TestCase(20f / 9f, 60f)]
        [TestCase(1.1f, 86.0f)]
        [TestCase(1f, 91.5f)]
        [TestCase(0.5f, 91.5f)]
        public void VerticalFov_EachScreen_IsTheNumberOfTheGdd(float aspect, float expected) =>
            Assert.AreEqual(expected, CameraMath.VerticalFov(60f, aspect), 0.2f);

        [Test]
        public void VerticalFov_NarrowScreen_ShowsAsMuchFromLeftToRight([Values(1f, 1.1f, 4f / 3f, 1.6f)] float aspect)
        {
            float fov = CameraMath.VerticalFov(60f, aspect);

            float expected = Camera.VerticalToHorizontalFieldOfView(60f, Wide);
            Assert.AreEqual(expected, Camera.VerticalToHorizontalFieldOfView(fov, aspect), 0.01f);
        }

        // AC-3. The three examples of decor_view_fit.

        [TestCase(Wide, 360f, 0f, 6.2f, -5.3f)]
        [TestCase(20f / 9f, 360f, 24f, 6.75f, -6.0f)]
        [TestCase(4f / 3f, 768f, 0f, 7.1f, -3.5f)]
        public void Decor_ExamplesOfTheGdd_GiveTheirCamera(
            float aspect, float heightDp, float safeBottomDp, float height, float z)
        {
            CameraPose pose = DecorPose(aspect, heightDp, safeBottomDp);

            Assert.AreEqual(2f, pose.Floor.X, 0.0001f);
            Assert.AreEqual(height, pose.Height, 0.1f);
            Assert.AreEqual(z, pose.Floor.Y, 0.1f);
            Assert.AreEqual(64f, pose.PitchDegrees);
        }

        [Test]
        public void Decor_EachScreen_ShowsTheWholeMapAboveTheTrayAndNoSmallerThanNeeded(
            [Values(1.1f, 4f / 3f, Wide, 20f / 9f)] float aspect, [Values(360f, 600f, 768f)] float heightDp,
            [Values(0f, 24f)] float safeBottomDp)
        {
            var eye = new TestEye(DecorPose(aspect, heightDp, safeBottomDp), aspect);
            FloorRect map = CameraSamples.Map;
            float trayTop = -1f + 2f * (Tray + safeBottomDp) / heightDp;

            // 4% on every side.
            Vector2 near = eye.Project(new Vector3(map.MaxX, 0f, map.MinZ));
            Vector2 far = eye.Project(new Vector3(map.MaxX, 0f, map.MaxZ));
            Assert.AreEqual(trayTop + 0.08f, near.y, 0.001f);
            Assert.LessOrEqual(far.y, 0.921f);
            Assert.LessOrEqual(near.x, 0.921f);
            Assert.Less(far.x, near.x);
            Assert.AreEqual(-near.x, eye.Project(new Vector3(map.MinX, 0f, map.MinZ)).x, 0.001f);

            // One of the two sides is used up, or the camera could be closer.
            Assert.AreEqual(0.92f, Mathf.Max(far.y, near.x), 0.001f);
        }

        [Test]
        public void FollowFactor_ThreeTimeConstants_LeavesAboutFivePercent() =>
            Assert.AreEqual(0.0498f, 1f - CameraMath.FollowFactor(5f, 0.6f), 0.0001f);

        [Test]
        public void Blend_Halfway_IsInTheMiddleWithTheFieldOfViewOfTheEnd()
        {
            var from = new CameraPose(new NVector2(0f, -4f), 6f, 50f, 0f, 60f);
            var to = new CameraPose(new NVector2(2f, -6f), 8f, 64f, 10f, 75f);

            CameraPose pose = CameraMath.Blend(from, to, 0.5f);

            Assert.AreEqual(new NVector2(1f, -5f), pose.Floor);
            Assert.AreEqual(7f, pose.Height);
            Assert.AreEqual(57f, pose.PitchDegrees);
            Assert.AreEqual(5f, pose.YawDegrees);
            Assert.AreEqual(75f, pose.VerticalFov);
        }

        // Shelves story 005. Straight down from 10 m, 60 degrees cover 11.547 m; 5 m up there is half of it.
        [TestCase(0f, 0f, 0f, 11.547f)]
        [TestCase(0f, 5f, 0f, 5.7735f)]
        [TestCase(4f, 0f, 3f, 11.547f)]
        public void MetresPerPixel_LookingDown_IsTheHeightOfThePictureThere(float x, float y, float z, float expected)
        {
            var pose = new CameraPose(NVector2.Zero, 10f, 90f, 0f, 60f);

            float actual = CameraMath.MetresPerPixel(pose, new System.Numerics.Vector3(x, y, z), 1000f);

            Assert.AreEqual(expected / 1000f, actual, 0.00001f);
        }

        private static CameraPose DecorPose(float aspect, float heightDp, float safeBottomDp) => CameraMath.Decor(
            CameraSamples.Map, CameraSamples.Numbers(), CameraMath.VerticalFov(60f, aspect), aspect, heightDp,
            Tray + safeBottomDp);
    }
}
