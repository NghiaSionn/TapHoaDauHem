using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Who helps at the counter and at the computer, and some of the others on red stools in front of the shop. Rules:
    /// design/gdd/helpers.md. Main thread only.
    /// </summary>
    /// <example><code>helperView.LateTick(); // once per frame, after the customers</code></example>
    public sealed class HelperView : GameView
    {
        [SerializeField, Tooltip("Stands beside the counter and looks along +z. Its guests are the people who help.")]
        private CustomerModel _model;

        [SerializeField, Tooltip("Stands beside the computer and looks along +z. The same people.")]
        private CustomerModel _orderModel;

        [SerializeField, Tooltip("What each of them looks like, sitting. In the order of the numbers of the helpers.")]
        private Mesh[] _sitting = Array.Empty<Mesh>();

        [SerializeField, Tooltip("What each of them does while nobody pays.")]
        private HelperHabit[] _habits = Array.Empty<HelperHabit>();

        [SerializeField, Tooltip("The stools in front of the shop.")]
        private MeshFilter[] _stools = Array.Empty<MeshFilter>();

        private IHelpers _helpers;
        private ICheckout _checkout;
        private IGameClock _clock;
        private HelperFigure _cashier;
        private HelperFigure _orderer;
        private GameObject[] _stoolObjects = Array.Empty<GameObject>();

        /// <summary>What each of them does without work, in the order of the numbers of the helpers.</summary>
        public IReadOnlyList<HelperHabit> Habits => _habits;

        /// <summary>False when a field is empty.</summary>
        public bool HasAllParts => _model != null && _model.HasAllParts && _orderModel != null
            && _orderModel.HasAllParts && _sitting.Length > 0
            && _habits.Length == _sitting.Length && Array.TrueForAll(_sitting, mesh => mesh != null)
            && Array.TrueForAll(_stools, stool => stool != null);

        /// <summary>Whether there are clothes and a habit for each of them. The check before a build reads it.</summary>
        /// <example><code>bool isDressed = view.HasEverybody(helperTuningAsset.Read());</code></example>
        public bool HasEverybody(HelperTuning tuning)
        {
            foreach (HelperDef person in tuning.People)
            {
                if (_model == null || !_model.HasGuest(person.Id) || !_orderModel.HasGuest(person.Id)) return false;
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
            _cashier = new HelperFigure(_model);
            _orderer = new HelperFigure(_orderModel);
            _stoolObjects = Array.ConvertAll(_stools, stool => stool.gameObject);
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

        /// <summary>Moves whoever stands and works. Allocates nothing.</summary>
        public void LateTick()
        {
            double now = _clock.GameTime;
            if (_cashier.IsThere)
            {
                _cashier.Draw(
                    _checkout.IsHelperServing ? HelperMotion.Scan(now) : HelperMotion.Idle(_cashier.Habit, now),
                    _clock.GameDelta, now);
            }

            if (_orderer.IsThere) _orderer.Draw(HelperMotion.Idle(_orderer.Habit, now), _clock.GameDelta, now);
        }

        /// <summary>The one who orders is glad about each order.</summary>
        /// <example><code>orderer.Ordered += helperView.SmileAtOrder;</code></example>
        public void SmileAtOrder(string goodId) => _orderer.SmileAt(_clock.GameTime);

        private void Show()
        {
            Show(_cashier, _helpers.At(HelperRole.Counter));
            Show(_orderer, _helpers.At(HelperRole.Orders));
            Seat();
        }

        private void Show(HelperFigure figure, HelperDef worker) =>
            figure.Wear(worker, worker == null ? default : _habits[IndexOf(worker)], _clock.GameTime);

        // The last ones who came sit there: the player wants to see the new faces.
        private void Seat()
        {
            int person = _helpers.All.Count - 1;
            for (int i = 0; i < _stools.Length; i++)
            {
                while (person >= 0 && !IsSitting(_helpers.All[person].Id)) person--;
                UiParts.Show(_stoolObjects[i], person >= 0);
                if (person >= 0) _stools[i].sharedMesh = _sitting[person--];
            }
        }

        private bool IsSitting(string id) => _helpers.Knows(id) && _helpers.RoleOf(id) == HelperRole.Resting;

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
            if (!paid.IsBySign) _cashier.SmileAt(_clock.GameTime);
        }
    }
}
