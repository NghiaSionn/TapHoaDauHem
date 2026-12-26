using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The thief with a noodle box over the head, and the sack. It only reads. Rules: design/gdd/thief.md. Main thread
    /// only.
    /// </summary>
    /// <example><code>thiefView.LateTick(); // once per frame, after the customers</code></example>
    public sealed class ThiefView : GameView
    {
        /// <summary>The name of the clothes in the model.</summary>
        public const string PersonId = "thief_noodle";

        // The sack over the shoulder, from the feet. Metres.
        private static readonly Vector3 SackAt = new Vector3(0.12f, 0.5f, -0.3f);
        private const float SackBounce = 0.05f;
        private const float BounceSpeed = 16f;

        // One unit makes the sack this big, and each more adds to it.
        private const float SmallSack = 0.6f;
        private const float SackGrowth = 0.2f;

        [SerializeField, Tooltip("Its only guest is the thief.")]
        private CustomerModel _model;

        [SerializeField, Tooltip("Not a child of the model. Its origin is in its middle.")]
        private Transform _sack;

        private Thief _thief;
        private IGameClock _clock;
        private HelperFigure _figure;
        private GameObject _sackObject;

        /// <summary>False when a field is empty or the clothes are missing.</summary>
        public bool HasAllParts => _model != null && _model.HasAllParts && _model.HasGuest(PersonId) && _sack != null;

        /// <summary>Connects the view.</summary>
        public void Bind(Thief thief, IGameClock clock)
        {
            _thief = thief;
            _clock = clock;
            _figure = new HelperFigure(_model);
            _sackObject = _sack.gameObject;
            _sackObject.SetActive(false);
        }

        /// <inheritdoc/>
        public override void Unbind() => _thief = null;

        /// <summary>Moves the thief and the sack. Allocates nothing.</summary>
        public void LateTick()
        {
            double now = _clock.GameTime;
            bool isThere = _thief.State != ThiefState.Away;
            _figure.Wear(isThere ? PersonId : null, now);
            UiParts.Show(_sackObject, isThere && _thief.UnitsInSack > 0);
            if (!isThere) return;

            HelperPose pose = ThiefMotion.At(_thief.State, now - _thief.StateSince);
            _figure.Walk(_thief.Position, _thief.FacingDegrees, pose, true, _clock.GameDelta, now);
            if (_thief.UnitsInSack == 0) return;

            Quaternion turn = _figure.Place.rotation;
            float bounce = _thief.State == ThiefState.Fleeing
                ? SackBounce * Mathf.Abs(Mathf.Sin((float)(now % 60d) * BounceSpeed)) : 0f;
            _sack.SetPositionAndRotation(_figure.Place.position + turn * SackAt + Vector3.up * bounce, turn);
            _sack.localScale = Vector3.one * (SmallSack + SackGrowth * (_thief.UnitsInSack - 1));
        }
    }
}
