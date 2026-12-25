using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// The numbers of the gift machine and of the favours for the neighbours, edited in the Inspector. Rules:
    /// design/gdd/gift-machine.md and design/gdd/errands.md. Main thread only.
    /// </summary>
    /// <example><code>GiftTuning numbers = giftTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Gift Tuning")]
    public sealed class GiftTuningAsset : TuningAsset<GiftTuning>
    {
        [SerializeField, Range(1, 500), Tooltip("One turn. Thousands of dong.")]
        private int _price = 80;

        [SerializeField, Range(0f, 1f), Tooltip("Chance of a rare toy. The machine shows it. 0 to 1.")]
        private float _rareChance = 0.21f;

        [SerializeField, Range(0f, 1f), Tooltip("Chance of an epic toy. The machine shows it. 0 to 1.")]
        private float _epicChance = 0.04f;

        [SerializeField, Range(1, 50), Tooltip("At the latest this turn gives a rare toy or better. Turns.")]
        private int _rareWithin = 10;

        [SerializeField, Range(1, 200), Tooltip("At the latest this turn gives an epic toy. Turns.")]
        private int _epicWithin = 40;

        [SerializeField, Range(0, 20), Tooltip("For a second common toy. Shells.")]
        private int _commonShells = 1;

        [SerializeField, Range(0, 20), Tooltip("For a second rare toy. Shells.")]
        private int _rareShells = 3;

        [SerializeField, Range(0, 50), Tooltip("For a second epic toy. Shells.")]
        private int _epicShells = 10;

        [SerializeField, Range(1, 50), Tooltip("Pay for one turn. Shells.")]
        private int _shellsPerTurn = 10;

        [SerializeField, Range(0, 10), Tooltip("In a new shop. Tickets.")]
        private int _firstTickets = 1;

        [SerializeField, Range(0.1f, 5f), Tooltip("From the push of the button to the open egg. Seconds.")]
        private float _turnTime = 1.8f;

        [SerializeField, Range(1, 60), Tooltip("A favour: sell so many of some goods. Units.")]
        private int _errandUnits = 15;

        [SerializeField, Range(1, 60), Tooltip("A favour: serve so many guests. Guests.")]
        private int _errandGuests = 25;

        [SerializeField, Range(1, 100), Tooltip("A favour: put so many on the shelves. Units.")]
        private int _errandStock = 36;

        [SerializeField, Range(1, 500), Tooltip("Instead of a ticket when the machine has nothing new. Thousands of dong.")]
        private int _errandMoney = 40;

        [SerializeField, Range(0f, 120f), Tooltip("From one favour to the next. Seconds of game time.")]
        private float _errandGap = 20f;

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => GiftTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override GiftTuning Read() => new GiftTuning(
            _price, _rareChance, _epicChance, _rareWithin, _epicWithin, _commonShells, _rareShells, _epicShells,
            _shellsPerTurn, _firstTickets, _turnTime, _errandUnits, _errandGuests, _errandStock, _errandMoney, _errandGap);
    }
}
