using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The only place that converts between floor points in Logic and Unity world positions, in metres.
    /// Floor X is Unity x and floor Y is Unity z. Rules: ADR-0001, section 1.
    /// Thread-safe, allocates nothing.
    /// </summary>
    public static class FloorSpace
    {
        /// <summary>Converts a floor point to a Unity position at height <paramref name="y"/>.</summary>
        /// <example><code>transform.position = FloorSpace.ToUnity(player.Position);</code></example>
        public static Vector3 ToUnity(NVector2 floor, float y = 0f) => new Vector3(floor.X, y, floor.Y);

        /// <summary>Converts a Unity position to a floor point. The height is dropped.</summary>
        /// <example><code>NVector2 spot = FloorSpace.ToFloor(marker.transform.position);</code></example>
        public static NVector2 ToFloor(Vector3 position) => new NVector2(position.x, position.z);
    }
}
