using System;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The formulas of the camera. Rules: design/gdd/camera-hud.md, Formulas; decor_view_fit of
    /// design/gdd/decorate-mode.md; ADR-0008, section 4. Pure functions, thread-safe, allocate nothing.
    /// </summary>
    public static class CameraMath
    {
        // The screen the game is designed for. A definition, not a balance value.
        private const float DesignAspect = 16f / 9f;

        // The game runs in landscape. An upright window would look over the horizon.
        private const float MinAspect = 1f;

        /// <summary>
        /// Returns the vertical field of view in degrees. A screen narrower than 16:9 gets a larger one, so it shows
        /// as much from left to right.
        /// </summary>
        /// <param name="baseFov">The vertical field of view at 16:9, in degrees.</param>
        /// <param name="aspect">Width by height of the screen.</param>
        /// <example><code>float fov = CameraMath.VerticalFov(60f, 4f / 3f); // 75.2</code></example>
        public static float VerticalFov(float baseFov, float aspect)
        {
            if (aspect >= DesignAspect) return baseFov;

            float halfWidth = TanOfHalf(baseFov) * DesignAspect;
            return 2f * ToDegrees(MathF.Atan(halfWidth / Math.Max(aspect, MinAspect)));
        }

        /// <summary>Returns the pose that looks at a floor point while playing.</summary>
        /// <param name="target">The shopkeeper. Outside the frame the camera looks at its nearest edge.</param>
        /// <param name="frame">Where the camera may look, from the map.</param>
        /// <param name="tuning">The numbers of the camera.</param>
        /// <param name="fov">From <see cref="VerticalFov"/>.</param>
        /// <example><code>CameraPose pose = CameraMath.Play(shopkeeper.Position, frame, tuning, fov);</code></example>
        public static CameraPose Play(Vector2 target, in FloorRect frame, CameraTuning tuning, float fov)
        {
            var focus = new Vector2(
                Math.Clamp(target.X, frame.MinX, frame.MaxX), Math.Clamp(target.Y, frame.MinZ, frame.MaxZ));
            return new CameraPose(focus - new Vector2(0f, tuning.Back), tuning.Height, tuning.Pitch, 0f, fov);
        }

        /// <summary>
        /// Returns the pose that shows the whole map between the tray and the upper edge of the screen.
        /// </summary>
        /// <param name="map">The whole map.</param>
        /// <param name="tuning">The numbers of the camera.</param>
        /// <param name="fov">From <see cref="VerticalFov"/>.</param>
        /// <param name="aspect">Width by height of the screen.</param>
        /// <param name="heightDp">Height of the screen in dp.</param>
        /// <param name="coveredDp">Height at the bottom that is not free: the tray and the strip below it.</param>
        /// <example><code>CameraPose pose = CameraMath.Decor(map, tuning, 60f, 16f / 9f, 360f, 112f);</code></example>
        public static CameraPose Decor(
            in FloorRect map, CameraTuning tuning, float fov, float aspect, float heightDp, float coveredDp) =>
            Fit(map, tuning.DecorFitMargin, tuning.DecorPitch, fov, aspect, coveredDp / heightDp);

        /// <summary>Returns the floor that the grid of a shop covers.</summary>
        /// <example><code>FloorRect map = CameraMath.MapOf(layout);</code></example>
        public static FloorRect MapOf(IShopLayoutRead layout)
        {
            Vector2 near = layout.CellCenter(new Cell(0, 0)) - new Vector2(ShopMap.CellSize / 2f);
            return new FloorRect(
                near.X, near.X + layout.Width * ShopMap.CellSize, near.Y, near.Y + layout.Depth * ShopMap.CellSize);
        }

        /// <summary>
        /// Returns the pose that shows the whole map: decor_view_fit. The decorate mode and the daily photo use it.
        /// </summary>
        /// <param name="map">The whole map.</param>
        /// <param name="margin">Room left free at each edge, as a part of the picture.</param>
        /// <param name="pitchDegrees">How far the camera looks down.</param>
        /// <param name="fov">From <see cref="VerticalFov"/>.</param>
        /// <param name="aspect">Width by height of the picture.</param>
        /// <param name="covered">The part of the height at the bottom that is not free, 0 to 1.</param>
        /// <example><code>CameraPose pose = CameraMath.Fit(map, 0.04f, 50f, 60f, 1232f / 584f, 0f);</code></example>
        public static CameraPose Fit(
            in FloorRect map, float margin, float pitchDegrees, float fov, float aspect, float covered)
        {
            float tan = TanOfHalf(fov);

            // Where the near and the far edge of the map go on the screen: -1 is the bottom, 1 the top.
            float nearOnScreen = -1f + 2f * covered + 2f * margin;
            float farOnScreen = 1f - 2f * margin;

            // How far down the rays through those two lines go.
            float pitch = ToRadians(pitchDegrees);
            float nearOffset = MathF.Atan(nearOnScreen * tan);
            float nearAngle = pitch - nearOffset;
            float farAngle = pitch - MathF.Atan(farOnScreen * tan);
            float nearCot = 1f / MathF.Tan(nearAngle);
            float farCot = 1f / MathF.Tan(farAngle);

            float heightForDepth = (map.MaxZ - map.MinZ) / (farCot - nearCot);

            // At the near edge, where the map is the widest on the screen.
            float heightForWidth = (map.MaxX - map.MinX) / 2f * MathF.Sin(nearAngle)
                / ((1f - 2f * margin) * tan * aspect * MathF.Cos(nearOffset));

            float height = Math.Max(heightForDepth, heightForWidth);
            var floor = new Vector2((map.MinX + map.MaxX) / 2f, map.MinZ - height * nearCot);
            return new CameraPose(floor, height, pitchDegrees, 0f, fov);
        }

        /// <summary>
        /// Returns the part of the way that the camera goes in one frame. Many short frames and a few long ones give
        /// the same result.
        /// </summary>
        /// <param name="rate">From <see cref="CameraTuning.FollowRate"/>.</param>
        /// <param name="dt">Seconds.</param>
        /// <example><code>position += (target - position) * CameraMath.FollowFactor(5f, dt);</code></example>
        public static float FollowFactor(float rate, float dt) => 1f - MathF.Exp(-rate * dt);

        /// <summary>
        /// Returns a pose between two others. The field of view is the one of <paramref name="to"/>: it belongs to
        /// the screen, not to the way.
        /// </summary>
        /// <param name="from">The pose at 0.</param>
        /// <param name="to">The pose at 1.</param>
        /// <param name="t">0 to 1.</param>
        /// <example><code>Pose = CameraMath.Blend(_from, target, Ease.Smooth(progress));</code></example>
        public static CameraPose Blend(in CameraPose from, in CameraPose to, float t) => new CameraPose(
            Vector2.Lerp(from.Floor, to.Floor, t), Lerp(from.Height, to.Height, t),
            Lerp(from.PitchDegrees, to.PitchDegrees, t), Lerp(from.YawDegrees, to.YawDegrees, t), to.VerticalFov);

        /// <summary>Returns how many metres one pixel covers at a point, across the view. For things of a fixed size.</summary>
        /// <param name="pose">The pose of the camera.</param>
        /// <param name="point">x, height and z of the point, in metres. It must be in front of the camera.</param>
        /// <param name="screenHeight">Height of the picture, in pixels.</param>
        /// <example><code>float width = 32f * pixelsPerDp * CameraMath.MetresPerPixel(pose, point, 1080f);</code></example>
        public static float MetresPerPixel(in CameraPose pose, Vector3 point, float screenHeight)
        {
            return 2f * Depth(pose, point) * TanOfHalf(pose.VerticalFov) / screenHeight;
        }

        /// <summary>True for a point that the camera has behind it, where a place on the screen is turned around.</summary>
        /// <param name="pose">The camera.</param>
        /// <param name="floor">The point on the floor.</param>
        /// <param name="height">Metres over the floor.</param>
        /// <example><code>bool isBehind = CameraMath.IsBehind(rig.Pose, box, 0.9f);</code></example>
        public static bool IsBehind(in CameraPose pose, Vector2 floor, float height) =>
            Depth(pose, new Vector3(floor.X, height, floor.Y)) <= 0f;

        // Metres from the camera to the point, along the way it looks.
        private static float Depth(in CameraPose pose, Vector3 point)
        {
            float pitch = ToRadians(pose.PitchDegrees);
            float yaw = ToRadians(pose.YawDegrees);
            var forward = new Vector3(
                MathF.Cos(pitch) * MathF.Sin(yaw), -MathF.Sin(pitch), MathF.Cos(pitch) * MathF.Cos(yaw));
            return Vector3.Dot(point - new Vector3(pose.Floor.X, pose.Height, pose.Floor.Y), forward);
        }

        private static float Lerp(float from, float to, float t) => from * (1f - t) + to * t;

        private static float TanOfHalf(float degrees) => MathF.Tan(ToRadians(degrees) / 2f);

        private static float ToRadians(float degrees) => degrees * MathF.PI / 180f;

        private static float ToDegrees(float radians) => radians * 180f / MathF.PI;
    }
}
