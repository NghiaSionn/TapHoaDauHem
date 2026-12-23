using System.Collections.Generic;
using System.Numerics;

namespace TapHoa.Logic.Core
{
    /// <summary>
    /// Finds the way across the shop. Rules: ADR-0005, sections 3 to 6. Main thread only.
    /// </summary>
    /// <example><code>
    /// // One list for each customer, made once.
    /// if (!pathfinder.TryFindPath(position, shelfSpot, _path)) _path.Add(shelfSpot);
    /// </code></example>
    public interface IPathfinder
    {
        /// <summary>
        /// Empties <paramref name="result"/> and fills it with the points to walk to, in order, without the point
        /// stood on. At least one point when a way was found. A point off the grid is reached in a straight line
        /// from the closest walkable cell. A point on a cell nobody walks on is replaced by the middle of the
        /// closest walkable cell. Returns false, with an empty list and an error in the log, only when the map is
        /// wrong or not loaded: decor never blocks the way.
        /// </summary>
        bool TryFindPath(Vector2 from, Vector2 to, List<Vector2> result);
    }
}
