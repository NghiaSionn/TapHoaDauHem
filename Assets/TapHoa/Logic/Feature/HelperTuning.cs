using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>Somebody of the alley who may come and help. Immutable. Rules: design/gdd/helpers.md.</summary>
    /// <example><code>var teo = new HelperDef("help_teo", "Tèo Dép", "Khoan, rớt dép rồi!", isStar: false);</code></example>
    public sealed class HelperDef
    {
        /// <summary>Copies the data. Nothing is checked here.</summary>
        public HelperDef(string id, string shortName, string line, bool isStar)
        {
            Id = id;
            ShortName = shortName ?? string.Empty;
            Line = line ?? string.Empty;
            IsStar = isStar;
        }

        /// <summary>Fixed ID, for example <c>help_teo</c>. It is in the save file.</summary>
        public string Id { get; }

        /// <summary>Name shown to the player.</summary>
        public string ShortName { get; }

        /// <summary>What they say at the door.</summary>
        public string Line { get; }

        /// <summary>A star of the alley comes less often. They work no faster than anybody else.</summary>
        public bool IsStar { get; }
    }

    /// <summary>
    /// The people who help and their numbers. Immutable. Rules: design/gdd/helpers.md, Tuning Knobs. A system may only use
    /// numbers that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>float pace = tuning.Value.Speed;</code></example>
    public sealed class HelperTuning
    {
        /// <summary>Letters that fit into two rows of a bubble.</summary>
        public const int LongestLine = 32;

        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        /// <param name="people">The first one comes as a present, the others knock.</param>
        /// <param name="prices">Of the first, second, ... knock.</param>
        public HelperTuning(
            float waitTime, float speed, float starChance, int starWithin, float knockTime, float walkSpeed,
            float orderTime, IReadOnlyList<int> prices, IReadOnlyList<HelperDef> people,
            IReadOnlyList<int> skillSteps = null, float skillBonus = 0.1f, int sweepWork = 3, int orderWork = 6)
        {
            WaitTime = waitTime;
            Speed = speed;
            StarChance = starChance;
            StarWithin = starWithin;
            KnockTime = knockTime;
            WalkSpeed = walkSpeed;
            OrderTime = orderTime;
            Prices = prices ?? Array.Empty<int>();
            People = people ?? Array.Empty<HelperDef>();
            SkillSteps = skillSteps ?? Array.Empty<int>();
            SkillBonus = skillBonus;
            SweepWork = sweepWork;
            OrderWork = orderWork;
        }

        /// <summary>So much work brings each point of skill.</summary>
        public IReadOnlyList<int> SkillSteps { get; }

        /// <summary>How much faster each point makes. Part of the speed.</summary>
        public float SkillBonus { get; }

        /// <summary>Work of one swept piece. A scanned or shelved unit is 1.</summary>
        public int SweepWork { get; }

        /// <summary>Work of one ordered box.</summary>
        public int OrderWork { get; }

        /// <summary>The points of skill for so much work.</summary>
        public int SkillFor(int work)
        {
            int points = 0;
            while (points < SkillSteps.Count && work >= SkillSteps[points]) points++;
            return points;
        }

        /// <summary>Work of one unit, piece or box.</summary>
        public int WorkOf(HelperRole role) =>
            role == HelperRole.Floor ? SweepWork : role == HelperRole.Orders ? OrderWork : 1;

        /// <summary>Guests and boxes wait so long for the shopkeeper before a helper begins. Seconds of game time.</summary>
        public float WaitTime { get; }

        /// <summary>How fast a helper scans and fills a shelf, as a part of the shopkeeper.</summary>
        public float Speed { get; }

        /// <summary>The part of the knocks that brings a star.</summary>
        public float StarChance { get; }

        /// <summary>At the latest this knock brings a star.</summary>
        public int StarWithin { get; }

        /// <summary>From the push of the button to the open door. Seconds of real time.</summary>
        public float KnockTime { get; }

        /// <summary>How fast the one who fills the shelves walks. Metres per second.</summary>
        public float WalkSpeed { get; }

        /// <summary>From one look at the shelves to the next one of the helper who orders. Seconds of game time.</summary>
        public float OrderTime { get; }

        /// <summary>What each knock costs. Thousands of dong.</summary>
        public IReadOnlyList<int> Prices { get; }

        /// <summary>Everybody, in the order of the board. The first one comes as a present.</summary>
        public IReadOnlyList<HelperDef> People { get; }

        /// <summary>Adds an error for each thing that breaks a rule, and a warning outside the safe range of the GDD.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>HelperTuning.Check(Read(), name, problems);</code></example>
        public static void Check(HelperTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("wait time", tuning.WaitTime, 0f, 60f, 1f, 8f);

            // Zero would never get done.
            check.Number("speed", tuning.Speed, 0.05f, 1f, 0.3f, 0.8f);
            check.Number("star chance", tuning.StarChance, 0f, 1f, 0.1f, 0.4f);
            check.Number("star within", tuning.StarWithin, 1f, 100f, 2f, 8f);
            check.Number("knock time", tuning.KnockTime, 0.1f, 10f, 1f, 4f);
            check.Number("walk speed", tuning.WalkSpeed, 0.1f, 10f, 1f, 3.2f);
            check.Number("order time", tuning.OrderTime, 0.5f, 600f, 3f, 20f);
            foreach (int price in tuning.Prices) check.Number("price", price, 0f, 100000f, 0f, 1000f);
            check.Number("skill bonus", tuning.SkillBonus, 0f, 1f, 0.05f, 0.2f);
            check.Number("sweep work", tuning.SweepWork, 0f, 100f, 1f, 6f);
            check.Number("order work", tuning.OrderWork, 0f, 100f, 2f, 12f);
            for (int i = 0; i < tuning.SkillSteps.Count; i++)
            {
                check.Number("skill step", tuning.SkillSteps[i], i == 0 ? 1f : tuning.SkillSteps[i - 1] + 1f, 1000000f, 50f, 5000f);
            }

            // A helper must stay slower than the player: helpers.md, Overview.
            if (tuning.Speed * (1f + tuning.SkillBonus * tuning.SkillSteps.Count) >= 1f)
            {
                problems.Add(new DataProblem(Severity.Error, source, "a skilled helper is as fast as the player"));
            }

            CheckPeople(tuning, source, problems);
        }

        private static void CheckPeople(HelperTuning tuning, string source, List<DataProblem> problems)
        {
            void Report(string message) => problems.Add(new DataProblem(Severity.Error, source, message));

            if (tuning.People.Count == 0) Report("there is nobody");
            if (tuning.Prices.Count < tuning.People.Count - 1) Report("a knock has no price");
            if (tuning.People.Count > 0 && tuning.People[0].IsStar) Report("the present is a star");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (HelperDef person in tuning.People)
            {
                if (string.IsNullOrEmpty(person.Id) || !ids.Add(person.Id)) Report($"ID '{person.Id}' is empty or twice");
                if (person.ShortName.Length == 0 || person.Line.Length == 0) Report($"{person.Id} has no name or no line");
                if (person.Line.Length > LongestLine) Report($"the line of {person.Id} is too long");
            }
        }
    }
}
