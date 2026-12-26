using System;
using System.Collections.Generic;
using System.Globalization;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>The festivals of the alley.</summary>
    /// <example><code>if (festivals.Today == Festival.Tet) ShowTheApricotTree();</code></example>
    public enum Festival
    {
        /// <summary>An ordinary day.</summary>
        None,

        /// <summary>The lunar new year.</summary>
        Tet,

        /// <summary>The full moon of the eighth lunar month.</summary>
        MidAutumn,
    }

    /// <summary>The main day of one festival in one year.</summary>
    /// <example><code>var day = new FestivalDay(Festival.Tet, "2027-02-06");</code></example>
    public readonly struct FestivalDay
    {
        /// <summary>Which festival.</summary>
        public readonly Festival Festival;

        /// <summary>Such as 2027-02-06, in Vietnam.</summary>
        public readonly string Date;

        /// <summary>One line of the calendar.</summary>
        public FestivalDay(Festival festival, string date)
        {
            Festival = festival;
            Date = date;
        }
    }

    /// <summary>The calendar and the numbers of the festivals. design/gdd/festivals.md, Tuning Knobs.</summary>
    /// <example><code>Festival today = tuning.At(new DateTime(2027, 2, 6));</code></example>
    public sealed class FestivalTuning
    {
        /// <summary>How dates are written, in the data and in the save file.</summary>
        public const string DateFormat = "yyyy-MM-dd";

        private readonly Festival[] _festivals;
        private readonly DateTime[] _days;
        private readonly bool _hasBadDate;
        private readonly string[] _tetGoods;
        private readonly string[] _moonGoods;

        /// <summary>Goods by their IDs, times in days, the gift in thousands of đồng.</summary>
        public FestivalTuning(
            IReadOnlyList<FestivalDay> days, int daysBefore, int tetDaysAfter, int gift, float pull, string[] tetGoods,
            string[] moonGoods)
        {
            if (days == null) throw new ArgumentNullException(nameof(days));
            _festivals = new Festival[days.Count];
            _days = new DateTime[days.Count];
            for (int i = 0; i < days.Count; i++)
            {
                _festivals[i] = days[i].Festival;
                if (!DateTime.TryParseExact(
                        days[i].Date, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _days[i]))
                {
                    _hasBadDate = true;
                }
            }

            DaysBefore = daysBefore;
            TetDaysAfter = tetDaysAfter;
            Gift = gift;
            Pull = pull;
            _tetGoods = tetGoods ?? Array.Empty<string>();
            _moonGoods = moonGoods ?? Array.Empty<string>();
        }

        /// <summary>The alley is dressed so many days before the main day.</summary>
        public int DaysBefore { get; }

        /// <summary>Tết goes on for so many days after its main day.</summary>
        public int TetDaysAfter { get; }

        /// <summary>The red envelope of a day, in thousands of đồng.</summary>
        public int Gift { get; }

        /// <summary>So many times more likely a guest goes to a shelf with goods of the festival.</summary>
        public float Pull { get; }

        /// <summary>The festival of a day. The time of the day does not matter.</summary>
        public Festival At(DateTime day)
        {
            for (int i = 0; i < _days.Length; i++)
            {
                int after = (day.Date - _days[i]).Days;
                if (after >= -DaysBefore && after <= (_festivals[i] == Festival.Tet ? TetDaysAfter : 0)) return _festivals[i];
            }

            return Festival.None;
        }

        /// <summary>True for goods that everybody wants at a festival.</summary>
        public bool IsGoodOf(Festival festival, string goodId) =>
            Array.IndexOf(festival == Festival.Tet ? _tetGoods : _moonGoods, goodId) >= 0 && festival != Festival.None;

        /// <summary>Reports a wrong calendar and numbers outside the ranges of the GDD.</summary>
        public static void Check(FestivalTuning tuning, string source, List<DataProblem> problems)
        {
            if (tuning._hasBadDate || tuning._days.Length == 0 || Array.IndexOf(tuning._festivals, Festival.None) >= 0)
            {
                problems.Add(new DataProblem(
                    Severity.Error, source, $"needs days, each with a festival and a date written {DateFormat}"));
            }

            var check = new RangeCheck(source, problems);
            check.Number("days before", tuning.DaysBefore, 0f, 30f, 3f, 15f);
            check.Number("days after Tết", tuning.TetDaysAfter, 0f, 30f, 2f, 10f);
            check.Number("gift", tuning.Gift, 0f, 100000f, 20f, 300f);
            check.Number("pull", tuning.Pull, 1f, 10f, 1.2f, 3f);
        }
    }
}
