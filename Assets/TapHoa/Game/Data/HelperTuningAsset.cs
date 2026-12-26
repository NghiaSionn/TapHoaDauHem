using System;
using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>
    /// Who helps in the shop, and how, edited in the Inspector. The IDs are in the save file: never change them. Rules:
    /// design/gdd/helpers.md. Main thread only.
    /// </summary>
    /// <example><code>HelperTuning numbers = helperTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Helper Tuning")]
    public sealed class HelperTuningAsset : TuningAsset<HelperTuning>
    {
        [SerializeField, Range(0f, 60f), Tooltip("Guests and boxes wait so long before a helper begins. Seconds of game time.")]
        private float _waitTime = 3f;

        [SerializeField, Range(0.05f, 1f), Tooltip("How fast a helper scans and fills a shelf. Part of the shopkeeper.")]
        private float _speed = 0.5f;

        [SerializeField, Range(0f, 1f), Tooltip("Chance of a star. The book shows it. 0 to 1.")]
        private float _starChance = 0.2f;

        [SerializeField, Range(1, 100), Tooltip("At the latest this knock brings a star. Knocks.")]
        private int _starWithin = 4;

        [SerializeField, Range(0.1f, 10f), Tooltip("From the push of the button to the open door. Seconds.")]
        private float _knockTime = 2.4f;

        [SerializeField, Range(0.1f, 10f), Tooltip("How fast the one who fills the shelves walks. Metres per second.")]
        private float _walkSpeed = 2.2f;

        [SerializeField, Range(0.5f, 600f), Tooltip("Between two orders of the helper who orders. Seconds of game time.")]
        private float _orderTime = 6f;

        [SerializeField, Tooltip("What the first, second, ... knock costs. Thousands of dong.")]
        private int[] _prices = { 0, 300, 400, 500, 600, 700 };

        [SerializeField, Tooltip("So much work brings the first, second and third point of skill. One scanned unit is 1.")]
        private int[] _skillSteps = { 150, 600, 2000 };

        [SerializeField, Range(0f, 1f), Tooltip("How much faster each point makes. Part of the speed.")]
        private float _skillBonus = 0.1f;

        [SerializeField, Range(0, 100), Tooltip("Work of one swept piece of litter.")]
        private int _sweepWork = 3;

        [SerializeField, Range(0, 100), Tooltip("Work of one ordered box.")]
        private int _orderWork = 6;

        [SerializeField, Tooltip("In the order of the book. The first one comes as a present.")]
        private Person[] _people = { new Person { Id = "help_somebody", Name = "Somebody", Line = "Hi!" } };

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => HelperTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override HelperTuning Read() => new HelperTuning(
            _waitTime, _speed, _starChance, _starWithin, _knockTime, _walkSpeed, _orderTime, (int[])_prices.Clone(),
            Array.ConvertAll(_people, person => new HelperDef(person.Id, person.Name, person.Line, person.IsStar)),
            (int[])_skillSteps.Clone(), _skillBonus, _sweepWork, _orderWork);

        [Serializable]
        private struct Person
        {
            [Tooltip("Begins with help_.")]
            public string Id;

            [Tooltip("In the book.")]
            public string Name;

            [Tooltip("Said at the door. Letters, at most 32.")]
            public string Line;

            [Tooltip("Comes less often. Works like everybody else.")]
            public bool IsStar;
        }
    }
}
