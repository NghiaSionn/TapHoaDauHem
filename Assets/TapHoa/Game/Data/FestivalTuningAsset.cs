using System;
using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.Data
{
    /// <summary>The calendar and the numbers of the festivals. design/gdd/festivals.md, Tuning Knobs.</summary>
    /// <example><code>FestivalTuning numbers = festivalTuningAsset.Read();</code></example>
    [CreateAssetMenu(menuName = "TapHoa/Festival Tuning")]
    public sealed class FestivalTuningAsset : TuningAsset<FestivalTuning>
    {
        // The lunar calendar of Vietnam. In 2030 its new year is one day before the one of China.
        [SerializeField, Tooltip("The first day of each lunar year, as 2027-02-06.")]
        private string[] _tet =
        {
            "2027-02-06", "2028-01-26", "2029-02-13", "2030-02-02", "2031-01-23", "2032-02-11", "2033-01-31",
            "2034-02-19", "2035-02-08", "2036-01-28",
        };

        [SerializeField, Tooltip("The full moon of each eighth lunar month, as 2027-09-15.")]
        private string[] _midAutumn =
        {
            "2027-09-15", "2028-10-03", "2029-09-22", "2030-09-12", "2031-10-01", "2032-09-19", "2033-09-08",
            "2034-09-26", "2035-09-16", "2036-10-04",
        };

        [SerializeField, Range(0, 30), Tooltip("Days before the main day.")]
        private int _daysBefore = 10;

        [SerializeField, Range(0, 30), Tooltip("Days after the main day.")]
        private int _tetDaysAfter = 7;

        [SerializeField, Range(0, 1000), Tooltip("The red envelope of each day. Thousands of dong.")]
        private int _gift = 100;

        [SerializeField, Range(1f, 10f), Tooltip("So many times more guests go to goods of the festival.")]
        private float _pull = 2f;

        [SerializeField, Tooltip("IDs of goods.")]
        private string[] _tetGoods = { "good_melon_seed", "good_candy", "good_tea" };

        [SerializeField, Tooltip("IDs of goods.")]
        private string[] _midAutumnGoods = { "good_mooncake", "good_candy", "good_tea" };

        /// <inheritdoc/>
        public override void Check(List<DataProblem> problems) => FestivalTuning.Check(Read(), name, problems);

        /// <inheritdoc/>
        public override FestivalTuning Read()
        {
            var days = new List<FestivalDay>();
            foreach (string date in _tet ?? Array.Empty<string>()) days.Add(new FestivalDay(Festival.Tet, date));
            foreach (string date in _midAutumn ?? Array.Empty<string>())
            {
                days.Add(new FestivalDay(Festival.MidAutumn, date));
            }

            return new FestivalTuning(
                days, _daysBefore, _tetDaysAfter, _gift, _pull, (string[])_tetGoods?.Clone(),
                (string[])_midAutumnGoods?.Clone());
        }
    }
}
