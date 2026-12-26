using System;
using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>What a look changes. The numbers are written in the asset: never change them.</summary>
    public enum LookKind
    {
        /// <summary>The tiles.</summary>
        Floor = 0,

        /// <summary>The paint, also outside.</summary>
        Wall = 1,
    }

    /// <summary>One floor or one paint.</summary>
    public readonly struct LookItem
    {
        /// <summary>Copies the values.</summary>
        public LookItem(string id, LookKind kind, int price)
        {
            Id = id;
            Kind = kind;
            Price = price;
        }

        /// <summary>Written in the save file: never change it.</summary>
        public string Id { get; }

        /// <summary>What it changes.</summary>
        public LookKind Kind { get; }

        /// <summary>Paid once. 0 for the one every shop has.</summary>
        public int Price { get; }
    }

    /// <summary>
    /// Every floor and every paint. Immutable. Rules: design/gdd/shop-look.md. A system may only use one that
    /// <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>foreach (LookItem item in tuning.Value.Items) AddCell(item);</code></example>
    public sealed class LookTuning
    {
        /// <summary>Keeps the list. Nothing is checked here.</summary>
        public LookTuning(IReadOnlyList<LookItem> items) => Items = items ?? Array.Empty<LookItem>();

        /// <summary>In the order of the screen. The first of each kind is the one of a new shop.</summary>
        public IReadOnlyList<LookItem> Items { get; }

        /// <summary>Adds an error for an item that breaks a rule, and a warning for a price outside the safe range.</summary>
        /// <param name="tuning">The items to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>LookTuning.Check(Read(), name, problems);</code></example>
        public static void Check(LookTuning tuning, string source, List<DataProblem> problems)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            var kinds = new HashSet<LookKind>();
            foreach (LookItem item in tuning.Items)
            {
                if (string.IsNullOrEmpty(item.Id) || !ids.Add(item.Id))
                {
                    problems.Add(new DataProblem(Severity.Error, source, $"the look \"{item.Id}\" has no ID of its own"));
                }

                bool isFirst = kinds.Add(item.Kind);
                if (isFirst != (item.Price == 0) || item.Price < 0)
                {
                    problems.Add(new DataProblem(
                        Severity.Error, source, $"{item.Id}: the first of each kind is free, and no other one is"));
                }
                else if (!isFirst && (item.Price < 80 || item.Price > 600))
                {
                    problems.Add(new DataProblem(
                        Severity.Warning, source, $"{item.Id}: the price {item.Price} is outside 80 to 600"));
                }
            }

            if (kinds.Count != 2)
            {
                problems.Add(new DataProblem(Severity.Error, source, "a new shop needs a floor and a paint"));
            }
        }
    }
}
