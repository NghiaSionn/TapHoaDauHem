using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Marks the counter, the computer, the delivery place or a shelf in the scene. The object stands where the
    /// shopkeeper has to stand. Everything else is measured from it, so moving the object moves all of it. The
    /// ring's size is not here: it is a balance number. Rules: ADR-0003, section 5. Main thread only.
    /// </summary>
    /// <example><code>NVector2 ringCenter = marker.Center;</code></example>
    public sealed class SpotMarker : MonoBehaviour
    {
        [SerializeField, Tooltip("Fixed ID, different for every spot. No unit.")]
        private string _id;

        [SerializeField, Tooltip("What the shopkeeper does here.")]
        private SpotKind _kind;

        [Header("Body, not for the delivery place")]
        [SerializeField, Tooltip("Middle of the body, from this object. Metres, x and z.")]
        private Vector2 _bodyOffset;

        [SerializeField, Tooltip("Width and depth of the body. Metres.")]
        private Vector2 _bodySize;

        [SerializeField, Tooltip("Sides where something fills the gap between the body and the free floor.")]
        private FilledSides _filledSides;

        [Header("Shelf only")]
        [SerializeField, Tooltip("Fixed ID of the shelf. Save files hold it. No unit.")]
        private string _shelfId;

        [SerializeField, Tooltip("Off in the small shop: the shelf comes with the bigger one.")]
        private bool _isInBigShopOnly;

        [SerializeField, Tooltip("On for a shelf the player buys and places. Its place here means nothing.")]
        private bool _isExtra;

        [SerializeField, Tooltip("What the shelf sells.")]
        private GoodAsset _good;

        [SerializeField, Tooltip("Where a customer stands to take goods, from this object. Metres, x and z.")]
        private Vector2 _pickOffset;

        [Header("Delivery place only")]
        [SerializeField, Tooltip("Where the boxes land, spot 0 first.")]
        private Transform[] _boxSpots = Array.Empty<Transform>();

        /// <summary>Fixed ID, for example <c>spot_counter</c>.</summary>
        public string Id => _id;

        /// <summary>What the shopkeeper does here.</summary>
        public SpotKind Kind => _kind;

        /// <summary>Where the shopkeeper stands, in metres on the floor.</summary>
        public NVector2 Center => FromHere(Vector2.zero);

        /// <summary>The middle of the body, in metres on the floor.</summary>
        public NVector2 BodyCenter => FromHere(_bodyOffset);

        /// <summary>Width and depth of the body in metres. Zero when there is none.</summary>
        public NVector2 BodySize => new NVector2(_bodySize.x, _bodySize.y);

        /// <summary>
        /// Sides where the gap between the body and the free floor is filled, so the check does not warn.
        /// </summary>
        public FilledSides FilledSides => _filledSides;

        /// <summary>Fixed ID of the shelf, for example <c>shelf_noodle</c>. Empty for other spots.</summary>
        public string ShelfId => _shelfId;

        /// <summary>The shelf is only there in the bigger shop.</summary>
        /// <example><code>int small = markers.Count(marker => !marker.IsInBigShopOnly);</code></example>
        public bool IsInBigShopOnly => _isInBigShopOnly;

        /// <summary>Whether the player buys the shelf and chooses its place: design/gdd/extra-shelves.md.</summary>
        /// <example><code>List&lt;SpotMarker&gt; fixedOnes = markers.Where(marker => !marker.IsExtra).ToList();</code></example>
        public bool IsExtra => _isExtra;

        /// <summary>What the shelf sells. Unity null for other spots.</summary>
        public GoodAsset Good => _good;

        /// <summary>Where a customer stands to take goods, in metres on the floor.</summary>
        public NVector2 PickSpot => FromHere(_pickOffset);

        /// <summary>Where a customer at <see cref="PickSpot"/> looks: straight at the body, along an axis.</summary>
        public float PickFacingDegrees =>
            Mathf.Round(FloorMath.ToDegrees(BodyCenter - PickSpot) / 90f) * 90f % 360f;

        /// <summary>Reads the spot for the rules.</summary>
        /// <example><code>SpotDef spot = marker.ReadSpot();</code></example>
        public SpotDef ReadSpot() => new SpotDef(_id, _kind, Center);

        /// <summary>
        /// Where the boxes land, in metres on the floor, spot 0 first. A slot that is empty in the Inspector is left
        /// out. Makes a new list each time, so read it once.
        /// </summary>
        /// <example><code>IReadOnlyList&lt;NVector2&gt; boxSpots = marker.ReadBoxSpots();</code></example>
        public IReadOnlyList<NVector2> ReadBoxSpots() =>
            _boxSpots.Where(spot => spot != null).Select(spot => FloorSpace.ToFloor(spot.position)).ToList();

        // The objects are never turned or scaled: the grid has no slanted cells.
        private NVector2 FromHere(Vector2 offset) =>
            FloorSpace.ToFloor(transform.position) + new NVector2(offset.x, offset.y);
    }
}
