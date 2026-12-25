using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// What a funny guest does with body and thing: design/gdd/funny-customers.md, trick_pose. The numbers are in the data
    /// asset: never change them.
    /// </summary>
    public enum Trick
    {
        /// <summary>Looks left and right, twice.</summary>
        Look = 0,

        /// <summary>Bends down and comes up again.</summary>
        Bow = 1,

        /// <summary>Leaves the floor for a moment.</summary>
        Float = 2,

        /// <summary>Falls asleep on two feet.</summary>
        Doze = 3,

        /// <summary>Turns around twice.</summary>
        Spin = 4,

        /// <summary>The thing closes and opens, twice.</summary>
        Pop = 5,

        /// <summary>Shakes a little.</summary>
        Rustle = 6,

        /// <summary>Hops four times and shakes the thing.</summary>
        Dance = 7,
    }

    /// <summary>One funny guest: who it is, the trick and the six lines. Immutable.</summary>
    /// <example><code>string text = guest.LineOf(visit: 1, FunnyMoment.Arriving);</code></example>
    public sealed class FunnyGuest
    {
        /// <summary>Lines of one guest: three for the odd visits, then three for the even ones.</summary>
        public const int LineCount = 6;

        /// <summary>Makes one. Nothing is checked here.</summary>
        public FunnyGuest(SpecialGuest guest, Trick trick, IReadOnlyList<string> lines)
        {
            Guest = guest ?? throw new ArgumentNullException(nameof(guest));
            Trick = trick;
            Lines = lines ?? Array.Empty<string>();
        }

        /// <summary>Who it is.</summary>
        public SpecialGuest Guest { get; }

        /// <summary>What it does.</summary>
        public Trick Trick { get; }

        /// <summary>Arriving, waiting and leaving on odd visits, then the same on even visits.</summary>
        public IReadOnlyList<string> Lines { get; }

        /// <summary>Returns the place of a line.</summary>
        /// <param name="visit">From 1.</param>
        internal static int LineIndex(int visit, FunnyMoment moment) => (visit % 2 == 0 ? 3 : 0) + (int)moment;

        /// <summary>Adds an error for each rule that a guest breaks.</summary>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <example><code>FunnyGuest.Check(asset.Read(), asset.name, problems);</code></example>
        public static void Check(IReadOnlyList<FunnyGuest> guests, string source, List<DataProblem> problems)
        {
            var known = new HashSet<string>(StringComparer.Ordinal);
            if (guests.Count < 2) Error("there must be two funny guests or more");
            foreach (FunnyGuest guest in guests)
            {
                string id = guest.Guest.Id ?? "";
                if (!id.StartsWith(Prefix, StringComparison.Ordinal) || id.Length == Prefix.Length)
                {
                    Error($"the funny guest \"{id}\" has an ID that does not begin with {Prefix}");
                    continue;
                }

                if (!known.Add(id)) Error($"{id} is there twice");
                if (!(guest.Guest.Height >= 0.5f && guest.Guest.Height <= 1f)) Error($"the height of {id} is outside 0.5 to 1");
                if (!(guest.Guest.Above >= 0f && guest.Guest.Above <= 2f)) Error($"the thing of {id} is outside 0 to 2 metres high");
                if (!Enum.IsDefined(typeof(Trick), guest.Trick)) Error($"{id} has no trick");
                if (guest.Lines.Count != LineCount) Error($"{id} has {guest.Lines.Count} lines, not {LineCount}");
                for (int i = 0; i < guest.Lines.Count; i++) SpeechLines.CheckLine($"{id}.{i + 1}", guest.Lines[i], Error);
            }

            void Error(string message) => problems.Add(new DataProblem(Severity.Error, source, message));
        }

        private const string Prefix = "fun_";
    }

    /// <summary>When a funny guest says something. The order is the order of the lines.</summary>
    internal enum FunnyMoment
    {
        /// <summary>At the door.</summary>
        Arriving = 0,

        /// <summary>First in the queue.</summary>
        Waiting = 1,

        /// <summary>After paying.</summary>
        Leaving = 2,
    }
}
