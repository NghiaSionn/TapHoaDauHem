using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The balance numbers of the customers, edited in the Inspector. Rules: design/gdd/customers.md, Tuning Knobs. Main
    /// thread only.
    /// </summary>
    /// <example><code>CustomerTuning numbers = customerTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Customer Tuning")]
    public sealed class CustomerTuningAsset : TuningAsset<CustomerTuning>
    {
        // The sliders are wider than the safe ranges of the GDD, so the check can warn.
        [Header("When they come")]
        [SerializeField, Range(0.5f, 60f), Tooltip("Shortest gap between two customers by day. Seconds.")]
        private float _gapMin = 5f;

        [SerializeField, Range(0.5f, 60f), Tooltip("Longest gap between two customers by day. Seconds.")]
        private float _gapMax = 9f;

        [SerializeField, Range(0.5f, 5f), Tooltip("The gap is this many times longer at night. Factor.")]
        private float _nightFactor = 1.7f;

        [SerializeField, Range(1, 10), Tooltip("At the same time, in the shop and the alley. Customers.")]
        private int _maxCustomers = 8;

        [SerializeField, Range(0f, 30f), Tooltip("From loading to the first customer. Seconds.")]
        private float _firstSpawn = 4f;

        [Header("What they take")]
        [SerializeField, Range(1, 3), Tooltip("Each wants 1 to this many. Units.")]
        private int _maxWants = 3;

        [SerializeField, Range(0f, 1f), Tooltip("Chance to take the next unit from the same shelf. 0 to 1.")]
        private float _stayChance = 0.5f;

        [SerializeField, Range(0f, 5f), Tooltip("Standing after taking a unit. Seconds.")]
        private float _pickTime = 0.8f;

        [SerializeField, Range(0f, 5f), Tooltip("A shrug at an empty shelf. Seconds.")]
        private float _shrugTime = 0.9f;

        [SerializeField, Range(1, 5), Tooltip("After this many shrugs they look no further. Shrugs.")]
        private int _maxShrugs = 2;

        [Header("Walking")]
        [SerializeField, Range(0.5f, 5f), Tooltip("Slower than the shopkeeper. Metres per second.")]
        private float _walkSpeed = 1.6f;

        [Header("Hearts")]
        [SerializeField, Range(0f, 5f), Tooltip("A new piece nearer than this gets a heart. Metres.")]
        private float _heartRadius = 1.5f;

        [SerializeField, Range(0f, 3f), Tooltip("Looking at the piece before the heart rises. Seconds.")]
        private float _heartTime = 0.6f;

        [SerializeField, Range(0, 5), Tooltip("From one customer in one visit. Hearts.")]
        private int _heartsPerVisit = 1;

        [Header("Leaving and standing")]
        [SerializeField, Range(0f, 3f), Tooltip("Waving when they leave without goods. Seconds.")]
        private float _waveTime = 0.7f;

        [SerializeField, Range(0f, 3f), Tooltip("Being happy after paying. Seconds.")]
        private float _happyTime = 0.7f;

        [SerializeField, Range(0f, 2f), Tooltip("Out of the queue after paying. Metres.")]
        private float _stepAside = 0.75f;

        [SerializeField, Range(0f, 1f), Tooltip("Appear at most this far beside the alley point. Metres.")]
        private float _spawnSpread = 0.3f;

        [SerializeField, Range(0f, 0.6f), Tooltip("Stand at most this far beside the pick spot. Metres.")]
        private float _pickSpread = 0.25f;

        [Header("Only for the picture")]
        [SerializeField, Range(0f, 5f), Tooltip("Steps while walking. Per second.")]
        private float _stepsPerSecond = 2f;

        [SerializeField, Range(30f, 1440f), Tooltip("How fast they turn. Degrees per second.")]
        private float _turnRate = 360f;

        [Header("Busy goods")]
        [SerializeField, Range(1f, 10f), Tooltip("How much more a shelf pulls while its goods are wanted. Times.")]
        private float _busyWeight = 3f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => CustomerTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override CustomerTuning Read() => new CustomerTuning(
            _gapMin, _gapMax, _nightFactor, _maxCustomers, _firstSpawn, _maxWants, _stayChance, _pickTime, _shrugTime,
            _maxShrugs, _walkSpeed, _heartRadius, _heartTime, _heartsPerVisit, _waveTime, _happyTime, _stepAside,
            _spawnSpread, _pickSpread, _stepsPerSecond, _turnRate, _busyWeight);
    }
}
