using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// One ring on the floor: flat pictures until the real rings exist (ADR-0007). It breathes while the shopkeeper is
    /// inside, shows the progress disc and is gone while the spots are locked. Rules:
    /// design/gdd/interaction-ring.md, Visual/Audio Requirements. Main thread only.
    /// </summary>
    /// <example><code>
    /// view.Bind(rings, realTime);
    /// view.LateTick(); // every LateUpdate, after the rules
    /// </code></example>
    [RequireComponent(typeof(SpotMarker))]
    public sealed class RingView : GameView
    {
        // design/gdd/interaction-ring.md, Visual/Audio Requirements.
        private const float InsideGrowth = 0.06f;
        private const float BreathGrowth = 0.03f;
        private const float BreathTime = 1f;
        private const float BlendTime = 0.1f;

        [SerializeField, Tooltip("Flat on the floor, 1 m wide at scale 1. Holds the edge, the disc and the picture.")]
        private Transform _ring;

        [SerializeField, Tooltip("The progress disc, inside the ring, as wide as the ring at scale 1.")]
        private Transform _disc;

        private IInteractionRings _rings;
        private IRealTime _time;
        private string _spotId;

        // 0 is a still ring, 1 breathes fully.
        private float _blend;
        private double _breathStart;

        /// <summary>Where the ring is and what it is for.</summary>
        public SpotMarker Marker => GetComponent<SpotMarker>();

        /// <summary>Whether every part is set. The check before a build reads it.</summary>
        public bool HasAllParts => _ring != null && _disc != null;

        /// <summary>Connects the view.</summary>
        public void Bind(IInteractionRings rings, IRealTime time)
        {
            _rings = rings;
            _time = time;
            _spotId = Marker.Id;
        }

        /// <inheritdoc/>
        public override void Unbind() => _rings = null;

        /// <summary>Updates the ring. Call it once per frame, after the rules.</summary>
        public void LateTick()
        {
            bool isShown = !_rings.IsLocked;
            if (_ring.gameObject.activeSelf != isShown) _ring.gameObject.SetActive(isShown);
            if (!isShown)
            {
                _blend = 0f;
                return;
            }

            float diameter = 2f * _rings.Radius(_spotId);
            float size = diameter * Breathe();
            _ring.localScale = new Vector3(size, size, 1f);

            float disc = _rings.DiscDiameter(_spotId) / diameter;
            if (_disc.gameObject.activeSelf != disc > 0f) _disc.gameObject.SetActive(disc > 0f);
            _disc.localScale = new Vector3(disc, disc, 1f);
        }

        // Real time, like the shopkeeper: a faster game clock must not make the rings nervous.
        private float Breathe()
        {
            bool isInside = IsInside();
            if (isInside && _blend <= 0f) _breathStart = _time.RealTime;

            _blend = Mathf.MoveTowards(_blend, isInside ? 1f : 0f, _time.RealDelta / BlendTime);
            float turn = 2f * Mathf.PI * (float)((_time.RealTime - _breathStart) % BreathTime) / BreathTime;
            return 1f + _blend * (InsideGrowth + BreathGrowth * Mathf.Sin(turn));
        }

        private bool IsInside()
        {
            IReadOnlyList<string> inside = _rings.InsideSpots;
            for (int i = 0; i < inside.Count; i++)
            {
                if (inside[i] == _spotId) return true;
            }

            return false;
        }
    }
}
