using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Numbers of the bigger shop. Immutable. Rules: design/gdd/shop-tier.md, Tuning Knobs. A system may only use numbers
    /// that <see cref="Check"/> found no error in.
    /// </summary>
    /// <example><code>bool isPaid = wallet.TryBuyPack(ShopSize.BigMapId, tuning.Value.Price);</code></example>
    public sealed class TierTuning
    {
        /// <summary>Copies the numbers. Nothing is checked here.</summary>
        public TierTuning(
            int price, int packsNeeded, float guestFactor, float coverTime, float extraShelfGuests = 0.05f)
        {
            Price = price;
            PacksNeeded = packsNeeded;
            GuestFactor = guestFactor;
            CoverTime = coverTime;
            ExtraShelfGuests = extraShelfGuests;
        }

        /// <summary>What the bigger shop costs. Coins.</summary>
        public int Price { get; }

        /// <summary>Packs that must be open first.</summary>
        public int PacksNeeded { get; }

        /// <summary>Customers come this many times as often.</summary>
        public float GuestFactor { get; }

        /// <summary>Seconds of real time in which the screen is covered, and again in which it is uncovered.</summary>
        public float CoverTime { get; }

        /// <summary>How much more often customers come for each shelf the player added. 0.05 is 5% more.</summary>
        /// <example><code>float factor = 1f + tuning.ExtraShelfGuests * extras.WorkingCount;</code></example>
        public float ExtraShelfGuests { get; }

        /// <summary>Adds an error for a number that breaks a rule, and a warning for one outside the safe range.</summary>
        /// <param name="tuning">The numbers to look at.</param>
        /// <param name="source">Put in <see cref="DataProblem.Source"/>: the asset name.</param>
        /// <param name="problems">The problems are added here.</param>
        /// <example><code>TierTuning.Check(Read(), name, problems);</code></example>
        public static void Check(TierTuning tuning, string source, List<DataProblem> problems)
        {
            var check = new RangeCheck(source, problems);
            check.Number("price", tuning.Price, 1f, Wallet.MaxBalance, 300f, 2000f);
            check.Number("packs needed", tuning.PacksNeeded, 0f, 20f, 2f, 3f);
            check.Number("guest factor", tuning.GuestFactor, 1f, 5f, 1f, 1.6f);
            check.Number("cover time", tuning.CoverTime, 0.05f, 5f, 0.3f, 1.5f);
            check.Number("extra shelf guests", tuning.ExtraShelfGuests, 0f, 1f, 0f, 0.1f);
        }
    }
}
