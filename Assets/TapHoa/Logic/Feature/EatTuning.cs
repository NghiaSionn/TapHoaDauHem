using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Numbers of eating in the shop. design/gdd/eat-in.md, Tuning Knobs.</summary>
    /// <example><code>if (tuning.IsFood("good_noodle")) TakeASeat();</code></example>
    public sealed class EatTuning
    {
        private readonly string[] _food;

        /// <summary>food: IDs of goods. The first one is eaten from a bowl.</summary>
        public EatTuning(
            string seatDecor, string tableDecor, string[] food, float chance, float eatTime, float tableReach, int pay,
            int tablePay)
        {
            SeatDecor = seatDecor;
            TableDecor = tableDecor;
            _food = food ?? Array.Empty<string>();
            Chance = chance;
            EatTime = eatTime;
            TableReach = tableReach;
            Pay = pay;
            TablePay = tablePay;
        }

        /// <summary>The decor that a guest sits on.</summary>
        public string SeatDecor { get; }

        /// <summary>The decor that makes a seat beside it better.</summary>
        public string TableDecor { get; }

        /// <summary>How likely a guest with something to eat takes a free seat.</summary>
        public float Chance { get; }

        /// <summary>From sitting down to getting up, in seconds of play.</summary>
        public float EatTime { get; }

        /// <summary>A table this near serves a seat, from middle to middle, in metres.</summary>
        public float TableReach { get; }

        /// <summary>For one seat, in thousands of đồng.</summary>
        public int Pay { get; }

        /// <summary>For one seat at a table, in thousands of đồng.</summary>
        public int TablePay { get; }

        /// <summary>True for goods that can be eaten at once.</summary>
        public bool IsFood(string goodId) => Array.IndexOf(_food, goodId) >= 0;

        /// <summary>True for the goods that come in a bowl.</summary>
        public bool IsInBowl(string goodId) => _food.Length > 0 && _food[0] == goodId;

        /// <summary>Reports numbers outside the ranges of the GDD.</summary>
        public static void Check(EatTuning tuning, string source, List<DataProblem> problems)
        {
            if (string.IsNullOrEmpty(tuning.SeatDecor) || string.IsNullOrEmpty(tuning.TableDecor)
                || tuning._food.Length == 0 || Array.Exists(tuning._food, string.IsNullOrEmpty))
            {
                problems.Add(new DataProblem(Severity.Error, source, "needs a seat, a table and something to eat"));
            }

            var check = new RangeCheck(source, problems);
            check.Number("chance", tuning.Chance, 0f, 1f, 0.2f, 0.8f);
            check.Number("eat time", tuning.EatTime, 1f, 60f, 5f, 15f);
            check.Number("table reach", tuning.TableReach, 0.1f, 5f, 0.8f, 1.6f);
            check.Number("pay", tuning.Pay, 0f, 1000f, 1f, 10f);
            check.Number("table pay", tuning.TablePay, tuning.Pay, 1000f, 2f, 20f);
        }
    }
}
