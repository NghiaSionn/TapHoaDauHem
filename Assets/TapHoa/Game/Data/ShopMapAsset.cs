using System.Linq;
using TapHoa.Logic.Core;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// One shop map, typed as text in the Inspector. The file is named after the ID. A new asset starts as the map
    /// of tier 1, to change from there. Rules: ADR-0003, section 4. Main thread only.
    /// </summary>
    /// <example><code>bool isUsable = MapRules.TryBuild(mapAsset.ToSource(), out ShopMap map, problems);</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Shop Map")]
    public sealed class ShopMapAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Fixed ID, same as the file name. Save files hold it. No unit.")]
        private string _id = ShopLayout.FirstMapId;

        [SerializeField, Tooltip("Cells from left to right.")]
        private int _width = 16;

        [SerializeField, Tooltip("Cells from near to far.")]
        private int _depth = 9;

        [SerializeField, Tooltip("One row of cells each, the farthest first. S floor, H alley, L aisle, X blocked, . outside.")]
        private string[] _rows =
        {
            "SXXXXXXXSSSS....",
            "SLLLLLLLXXSS....",
            "SSSSSSSSLLSS....",
            "SSSSSSSSSSSSHHHH",
            "SSSSSSSSSSSSHHHH",
            "SSSLLLLLLLSSHHHH",
            "SSXXXXSSSLLL....",
            "XLLLLLSSSLLL....",
            "XLLLLLSSSLLL....",
        };

        [SerializeField, Tooltip("Near left corner of the first cell. Metres, x and z.")]
        private Vector2 _origin = new Vector2(-4f, -3.5f);

        [SerializeField, Tooltip("Cells by which the cells of the tier before moved, to the right and away from the camera.")]
        private Vector2Int _shift;

        [SerializeField, Tooltip("Where customers appear and disappear. Metres, x and z.")]
        private Vector2 _alleyPoint = new Vector2(8f, -0.2f);

        [SerializeField, Tooltip("The point customers pass on the way in and out. Metres, x and z.")]
        private Vector2 _door = new Vector2(4.6f, -0.2f);

        [SerializeField, Tooltip("Where somebody looks who comes in. Degrees, 0 is away from the camera, clockwise.")]
        private float _doorFacing = -90f;

        [SerializeField, Tooltip("Where customers wait to pay, the first at the counter. Metres, x and z.")]
        private Vector2[] _queueSpots =
        {
            new Vector2(-1.2f, -0.6f), new Vector2(-0.35f, -0.6f), new Vector2(0.5f, -0.6f),
            new Vector2(1.35f, -0.6f),
        };

        [SerializeField, Tooltip("Where the shopkeeper stands after loading. Metres, x and z.")]
        private Vector2 _counterSpot = new Vector2(-1.2f, -2.6f);

        [SerializeField, Tooltip("Where the shopkeeper looks after loading. Degrees, 0 is away from the camera, clockwise.")]
        private float _counterFacing = 67.5f;

        [SerializeField, Tooltip("The camera's target stays between these x values. Metres.")]
        private Vector2 _cameraX = new Vector2(-2f, 5f);

        [SerializeField, Tooltip("The camera's target stays between these z values. Metres.")]
        private Vector2 _cameraZ = new Vector2(-2.8f, 1.8f);

        /// <summary>Copies the map to a new object for the checks in Logic. Nothing is checked here.</summary>
        /// <example><code>ShopMapSource source = mapAsset.ToSource();</code></example>
        public ShopMapSource ToSource() => new ShopMapSource
        {
            Id = _id,
            Width = _width,
            Depth = _depth,
            Rows = (string[])_rows.Clone(),
            Origin = ToFloor(_origin),
            Shift = new Cell(_shift.x, _shift.y),
            AlleyPoint = ToFloor(_alleyPoint),
            Door = ToFloor(_door),
            DoorFacingDegrees = _doorFacing,
            QueueSpots = _queueSpots.Select(ToFloor).ToArray(),
            CounterSpot = ToFloor(_counterSpot),
            CounterFacingDegrees = _counterFacing,
            CameraFrame = new FloorRect(_cameraX.x, _cameraX.y, _cameraZ.x, _cameraZ.y),
        };

        private static NVector2 ToFloor(Vector2 typed) => new NVector2(typed.x, typed.y);
    }
}
