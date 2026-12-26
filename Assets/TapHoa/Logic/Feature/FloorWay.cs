using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// The way of somebody across the floor, point by point. Used again for each way, so walking makes no garbage.
    /// </summary>
    internal sealed class FloorWay
    {
        private readonly List<Vector2> _points = new List<Vector2>(32);
        private int _next;

        /// <summary>Where the way ends.</summary>
        public Vector2 Goal { get; private set; }

        /// <summary>Finds the way to a place on the floor. With no way it goes straight, so nobody is ever stuck.</summary>
        public void Find(Vector2 from, Vector2 goal, IPathfinder pathfinder)
        {
            Goal = goal;
            _next = 0;
            if (pathfinder.TryFindPath(from, goal, _points)) return;

            _points.Clear();
            _points.Add(goal);
        }

        /// <summary>Forgets the way.</summary>
        public void Clear()
        {
            _points.Clear();
            _next = 0;
        }

        /// <summary>Moves the place this far at most. Returns true when the end of the way is reached.</summary>
        public bool Walk(ref Vector2 place, float distance)
        {
            while (_next < _points.Count)
            {
                Vector2 point = _points[_next];
                float left = Vector2.Distance(place, point);
                place = FloorMath.MoveTowards(place, point, distance);
                if (place != point) return false;

                distance = Math.Max(0f, distance - left);
                _next++;
            }

            return true;
        }
    }
}
