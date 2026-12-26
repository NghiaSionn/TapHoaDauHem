using System;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Who helps, at the end of the counter, and some of the others on red stools in front of the shop. Rules:
    /// design/gdd/helpers.md. Main thread only.
    /// </summary>
    /// <example><code>helperView.LateTick(); // once per frame, after the customers</code></example>
    public sealed class HelperView : GameView
    {
        // Seconds and degrees per second.
        private const float PopTime = 0.35f;
        private const float ArmSpeed = 360f;
        private const float GladTime = 1.2f;

        [SerializeField, Tooltip("Stands beside the counter and looks along +z. Its guests are the people who help.")]
        private CustomerModel _model;

        [SerializeField, Tooltip("What each of them looks like, sitting. In the order of the numbers of the helpers.")]
        private Mesh[] _sitting = Array.Empty<Mesh>();

        [SerializeField, Tooltip("What each of them does while nobody pays.")]
        private HelperHabit[] _habits = Array.Empty<HelperHabit>();

        [SerializeField, Tooltip("The stools in front of the shop.")]
        private MeshFilter[] _stools = Array.Empty<MeshFilter>();

        private IHelpers _helpers;
        private ICheckout _checkout;
        private IGameClock _clock;
        private GameObject _object;
        private GameObject[] _stoolObjects = Array.Empty<GameObject>();
        private Vector3 _leftShoulder;
        private Vector3 _rightShoulder;
        private HelperHabit _habit;
        private HelperPose _pose;
        private TimedMotion _pop;
        private double _gladUntil;
        private float _size = 1f;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _model != null && _model.HasAllParts && _sitting.Length > 0
            && _habits.Length == _sitting.Length && Array.TrueForAll(_sitting, mesh => mesh != null)
            && Array.TrueForAll(_stools, stool => stool != null);

        /// <summary>Whether there are clothes and a habit for each of them. The check before a build reads it.</summary>
        /// <example><code>bool isDressed = view.HasEverybody(helperTuningAsset.Read());</code></example>
        public bool HasEverybody(HelperTuning tuning)
        {
            foreach (HelperDef person in tuning.People)
            {
                if (_model == null || !_model.HasGuest(person.Id)) return false;
            }

            return tuning.People.Count == _sitting.Length;
        }

        /// <summary>Connects the view.</summary>
        public void Bind(IHelpers helpers, ICheckout checkout, IGameClock clock)
        {
            if (helpers.All.Count > _sitting.Length)
            {
                throw new InvalidOperationException($"{_sitting.Length} people sit, but {helpers.All.Count} may come");
            }

            _helpers = helpers;
            _checkout = checkout;
            _clock = clock;
            _object = _model.gameObject;
            _stoolObjects = Array.ConvertAll(_stools, stool => stool.gameObject);
            _leftShoulder = _model.LeftArm.localPosition;
            _rightShoulder = _model.RightArm.localPosition;
            _model.SetThing(null);
            _model.Bag.SetActive(false);
            _model.Heart.gameObject.SetActive(false);
            Show();
            _helpers.ShiftChanged += Show;
            _checkout.Paid += OnPaid;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_helpers == null) return;

            _helpers.ShiftChanged -= Show;
            _checkout.Paid -= OnPaid;
            _helpers = null;
        }

        /// <summary>Moves whoever works. Allocates nothing.</summary>
        public void LateTick()
        {
            if (!_object.activeSelf) return;

            double now = _clock.GameTime;
            HelperPose wanted = _checkout.IsHelperServing ? HelperMotion.Scan(now) : HelperMotion.Idle(_habit, now);

            // From the habit to the scanner and back without a jump.
            float step = ArmSpeed * _clock.GameDelta;
            _pose.LeftArm = Mathf.MoveTowards(_pose.LeftArm, wanted.LeftArm, step);
            _pose.RightArm = Mathf.MoveTowards(_pose.RightArm, wanted.RightArm, step);
            _pose.Turn = Mathf.MoveTowards(_pose.Turn, wanted.Turn, step);
            _pose.Lean = Mathf.MoveTowards(_pose.Lean, wanted.Lean, step);
            _pose.Nod = Mathf.MoveTowards(_pose.Nod, wanted.Nod, step);
            _pose.Height = wanted.Height;

            _model.Body.localPosition = new Vector3(0f, _pose.Height, 0f);
            _model.Body.localRotation = Quaternion.Euler(0f, _pose.Turn, _pose.Lean);
            _model.Head.localRotation = Quaternion.Euler(_pose.Nod, 0f, 0f);
            _model.LeftArm.localPosition = _leftShoulder;
            _model.RightArm.localPosition = _rightShoulder;
            _model.LeftArm.localRotation = Quaternion.Euler(-_pose.LeftArm, 0f, 0f);
            _model.RightArm.localRotation = Quaternion.Euler(-_pose.RightArm, 0f, 0f);
            _model.SetFace(
                now < _gladUntil ? FaceMood.Happy : GaitMath.IsBlinking(now, 1) ? FaceMood.Blink : FaceMood.Open);
            _model.transform.localScale = Vector3.one * (_size * Ease.OutBack(_pop.Progress(now)));
        }

        private void Show()
        {
            HelperDef worker = _helpers.OnShift;
            UiParts.Show(_object, worker != null);
            if (worker != null)
            {
                _model.SetGuest(worker.Id);
                _habit = _habits[IndexOf(worker)];
                _size = _model.Size;
                _pop = new TimedMotion(_clock.GameTime, PopTime);
                _gladUntil = _clock.GameTime + GladTime;
            }

            Seat(worker);
        }

        // The last ones who came sit there: the player wants to see the new faces.
        private void Seat(HelperDef worker)
        {
            int person = _helpers.All.Count - 1;
            for (int i = 0; i < _stools.Length; i++)
            {
                while (person >= 0 && (_helpers.All[person] == worker || !_helpers.Knows(_helpers.All[person].Id))) person--;
                UiParts.Show(_stoolObjects[i], person >= 0);
                if (person >= 0) _stools[i].sharedMesh = _sitting[person--];
            }
        }

        private int IndexOf(HelperDef person)
        {
            for (int i = 0; i < _helpers.All.Count; i++)
            {
                if (_helpers.All[i] == person) return i;
            }

            return 0;
        }

        private void OnPaid(PaidInfo paid)
        {
            if (_object.activeSelf) _gladUntil = _clock.GameTime + GladTime;
        }
    }
}
