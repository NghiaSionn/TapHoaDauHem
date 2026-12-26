using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The checkout on the screen: a scanned unit hops over the scanner into the paper bag, and the till opens for a
    /// moment when somebody pays. It moves by the game time. Rules: design/gdd/checkout.md, Visual/Audio Requirements.
    /// Main thread only.
    /// </summary>
    /// <example><code>
    /// view.Bind(checkout, customersView, shelfViews, clock);
    /// view.LateTick(); // every LateUpdate, after the customers
    /// </code></example>
    public sealed class CheckoutView : GameView
    {
        // design/gdd/checkout.md: 0.15 seconds. The rest is the look. Seconds and metres.
        private const float HopTime = 0.15f;
        private const float HopArc = 0.18f;
        private const float TillTime = 0.35f;
        private const float TillShift = 0.17f;

        // One slow frame may scan everything a customer has.
        private const int HopCount = 3;

        [SerializeField, Tooltip("The units hop over this point.")]
        private Transform _scanner;

        [SerializeField, Tooltip("The drawer of the till. It opens along its own -z.")]
        private Transform _drawer;

        private readonly Hop[] _hops = new Hop[HopCount];

        private ICheckout _checkout;
        private CustomersView _customers;
        private IGameClock _clock;
        private Vector3 _drawerPlace;
        private TimedMotion _till;
        private int _nextHop;

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts => _scanner != null && _drawer != null;

        /// <summary>Connects the view and makes the units that hop.</summary>
        /// <param name="goods">The model of one unit of each kind.</param>
        public void Bind(
            ICheckout checkout, CustomersView customers, IReadOnlyList<GoodModel> goods, IGameClock clock)
        {
            _checkout = checkout;
            _customers = customers;
            _clock = clock;
            _drawerPlace = _drawer.localPosition;
            for (int i = 0; i < _hops.Length; i++)
            {
                _hops[i].Unit = new UnitModel("Scanned Unit " + i, transform, goods);
                _hops[i].Unit.Root.rotation = Quaternion.Euler(0f, 0f, 90f);
            }

            _checkout.ItemScanned += OnItemScanned;
            _checkout.Paid += OnPaid;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_checkout == null) return;

            _checkout.ItemScanned -= OnItemScanned;
            _checkout.Paid -= OnPaid;
            _checkout = null;
        }

        /// <summary>Moves the units and the till. Call it once per frame, after the customers.</summary>
        public void LateTick()
        {
            double now = _clock.GameTime;
            for (int i = 0; i < _hops.Length; i++) UpdateHop(ref _hops[i], now);

            float open = Mathf.Sin(Mathf.PI * _till.Progress(now));
            _drawer.localPosition = _drawerPlace + _drawer.localRotation * new Vector3(0f, 0f, -TillShift * open);
        }

        private void UpdateHop(ref Hop hop, double now)
        {
            if (hop.GoodId == null) return;

            float progress = hop.Motion.Progress(now);
            if (progress >= 1f || !_customers.TryGetHands(hop.CustomerId, out Vector3 hands, out Vector3 bag))
            {
                hop.GoodId = null;
                hop.Unit.Show(null);
                return;
            }

            // From the hands to the scanner, and from there into the bag.
            Vector3 scanner = _scanner.position;
            Vector3 middle = progress < 0.5f
                ? Arc(hands, scanner, progress * 2f) : Arc(scanner, bag, progress * 2f - 1f);
            hop.Unit.Root.position = middle + Vector3.right * CustomersView.UnitHalfLength;
            hop.Unit.Show(hop.GoodId);
        }

        private static Vector3 Arc(Vector3 from, Vector3 to, float progress)
        {
            NVector3 place = FlightMath.Arc(
                new NVector3(from.x, from.y, from.z), new NVector3(to.x, to.y, to.z), HopArc, progress);
            return new Vector3(place.X, place.Y, place.Z);
        }

        private void OnItemScanned(ItemScannedInfo scanned)
        {
            if (scanned.IsBySign) return;

            ref Hop hop = ref _hops[_nextHop];
            _nextHop = (_nextHop + 1) % HopCount;
            hop.GoodId = scanned.GoodId;
            hop.CustomerId = scanned.CustomerId;
            hop.Motion = new TimedMotion(_clock.GameTime, HopTime);
        }

        private void OnPaid(PaidInfo paid)
        {
            if (!paid.IsBySign) _till = new TimedMotion(_clock.GameTime, TillTime);
        }

        private struct Hop
        {
            public UnitModel Unit;

            // Null while nothing hops.
            public string GoodId;
            public int CustomerId;
            public TimedMotion Motion;
        }
    }
}
