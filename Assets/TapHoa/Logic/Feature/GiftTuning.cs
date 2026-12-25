using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Numbers of the gift machine and of the favours for the neighbours. Immutable. Rules: design/gdd/gift-machine.md and
    /// design/gdd/errands.md, Tuning Knobs. A system may only use numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float common = 1f - tuning.Value.RareChance - tuning.Value.EpicChance;</code></example>
    public sealed class GiftTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public GiftTuning(
            int price, float rareChance, float epicChance, int rareWithin, int epicWithin, int commonShells,
            int rareShells, int epicShells, int shellsPerTurn, int firstTickets, float turnTime, int errandUnits,
            int errandGuests, int errandStock, int errandMoney, float errandGap)
        {
            Price = price;
            RareChance = rareChance;
            EpicChance = epicChance;
            RareWithin = rareWithin;
            EpicWithin = epicWithin;
            CommonShells = commonShells;
            RareShells = rareShells;
            EpicShells = epicShells;
            ShellsPerTurn = shellsPerTurn;
            FirstTickets = firstTickets;
            TurnTime = turnTime;
            ErrandUnits = errandUnits;
            ErrandGuests = errandGuests;
            ErrandStock = errandStock;
            ErrandMoney = errandMoney;
            ErrandGap = errandGap;
        }

        /// <summary>One turn, in thousands of đồng.</summary>
        public int Price { get; }

        /// <summary>Chance of a rare toy, 0 to 1. The machine shows it.</summary>
        public float RareChance { get; }

        /// <summary>Chance of an epic toy, 0 to 1. The machine shows it.</summary>
        public float EpicChance { get; }

        /// <summary>At the latest this turn after the last one gives a rare toy or better.</summary>
        public int RareWithin { get; }

        /// <summary>At the latest this turn after the last one gives an epic toy.</summary>
        public int EpicWithin { get; }

        /// <summary>Shells for a common toy that the player has already.</summary>
        public int CommonShells { get; }

        /// <summary>Shells for a rare toy that the player has already.</summary>
        public int RareShells { get; }

        /// <summary>Shells for an epic toy that the player has already.</summary>
        public int EpicShells { get; }

        /// <summary>So many shells pay for one turn.</summary>
        public int ShellsPerTurn { get; }

        /// <summary>Tickets in a new shop.</summary>
        public int FirstTickets { get; }

        /// <summary>From the push of the button to the open egg. Seconds.</summary>
        public float TurnTime { get; }

        /// <summary>A neighbour asks for this many units of some goods.</summary>
        public int ErrandUnits { get; }

        /// <summary>A neighbour sends this many guests.</summary>
        public int ErrandGuests { get; }

        /// <summary>A neighbour wants to see this many units put on the shelves.</summary>
        public int ErrandStock { get; }

        /// <summary>Thanks in money instead of a ticket, when the machine has nothing new. Thousands of đồng.</summary>
        public int ErrandMoney { get; }

        /// <summary>From one favour to the next. Seconds of game time.</summary>
        public float ErrandGap { get; }

        /// <summary>Shells for a second toy of this rarity.</summary>
        /// <example><code>shells += tuning.Value.ShellsFor(decor.Rarity);</code></example>
        public int ShellsFor(DecorRarity rarity) => rarity switch
        {
            DecorRarity.Epic => EpicShells,
            DecorRarity.Rare => RareShells,
            _ => CommonShells,
        };

        /// <summary>
        /// Adds an error for each number that breaks a rule, and a warning for each one outside the safe range of the GDD.
        /// </summary>
        /// <example><code>GiftTuning.Check(Read(), name, problems);</code></example>
        public static void Check(GiftTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("price", tuning.Price, 1f, 10000f, 30f, 200f);
            check.Number("rare chance", tuning.RareChance, 0.01f, 0.9f, 0.1f, 0.35f);
            check.Number("epic chance", tuning.EpicChance, 0.001f, 0.5f, 0.02f, 0.1f);
            check.Number("rare within", tuning.RareWithin, 1f, 100f, 5f, 15f);
            check.Number("epic within", tuning.EpicWithin, 1f, 500f, 20f, 60f);
            check.Number("common shells", tuning.CommonShells, 0f, 100f, 1f, 3f);
            check.Number("rare shells", tuning.RareShells, 0f, 100f, 2f, 6f);
            check.Number("epic shells", tuning.EpicShells, 0f, 100f, 5f, 15f);
            check.Number("shells per turn", tuning.ShellsPerTurn, 1f, 1000f, 5f, 20f);
            check.Number("first tickets", tuning.FirstTickets, 0f, 100f, 0f, 3f);
            check.Number("turn time", tuning.TurnTime, 0.1f, 20f, 0.8f, 3f);
            check.Number("errand units", tuning.ErrandUnits, 1f, 1000f, 4f, 24f);
            check.Number("errand guests", tuning.ErrandGuests, 1f, 1000f, 5f, 30f);
            check.Number("errand stock", tuning.ErrandStock, 1f, 1000f, 6f, 48f);
            check.Number("errand money", tuning.ErrandMoney, 1f, 10000f, 10f, 100f);
            check.Number("errand gap", tuning.ErrandGap, 0f, 600f, 2f, 60f);

            // Shells that pay for a whole turn would let the machine run for nothing.
            float back = tuning.EpicChance * tuning.EpicShells + tuning.RareChance * tuning.RareShells
                + (1f - tuning.RareChance - tuning.EpicChance) * tuning.CommonShells;
            if (tuning.RareChance + tuning.EpicChance >= 1f || back >= tuning.ShellsPerTurn / 2f)
            {
                problems.Add(new DataProblem(
                    Severity.Error, source, "the chances are 1 or more, or the shells of a turn pay for the next one"));
            }
        }
    }
}
