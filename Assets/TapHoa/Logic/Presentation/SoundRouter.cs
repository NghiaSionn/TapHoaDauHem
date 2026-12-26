using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Says which sounds belong to each event of the game. Rules: design/gdd/asmr-audio.md, rules 4 to 11.
    /// </summary>
    /// <remarks>
    /// Every method adds 0 to 3 calls to a list that is used again. Events that always make the same sound need no
    /// method here.
    /// </remarks>
    /// <example>
    /// <code>
    /// calls.Clear();
    /// router.Paid(info, calls);
    /// </code>
    /// </example>
    public sealed class SoundRouter
    {
        // Steps of the scale: a fifth and a third above the root.
        private const int ScanStep = 3;
        private const int GuideStep = 2;

        // Three soft notes that go up, a short beat apart.
        private static readonly int[] PackSteps = { 0, 4, 7 };
        private const float PackBeat = 0.12f;

        // A courier that left longer ago than this is not heard. The game was away.
        private const double MostDelay = 1.0;

        private readonly ITuned<AudioTuning> _tuning;
        private readonly ITuned<CheckoutTuning> _checkout;
        private readonly StockRun _run;
        private readonly Func<string, SoundMaterial> _materialOf;
        private readonly List<double> _departures = new List<double>();

        /// <summary>Creates the router.</summary>
        /// <param name="materialOf">Gives the material of a good.</param>
        public SoundRouter(
            ITuned<AudioTuning> tuning, ITuned<CheckoutTuning> checkout, Func<string, SoundMaterial> materialOf)
        {
            _tuning = tuning;
            _checkout = checkout;
            _run = new StockRun(tuning);
            _materialOf = materialOf;
        }

        /// <summary>The player walks into a ring. A shelf has no ring, and the end of a lock is no step.</summary>
        public void SpotEntered(SpotKind kind, bool wasLocked, List<SoundCall> into)
        {
            if (!wasLocked && kind != SpotKind.Shelf) into.Add(new SoundCall(SoundId.RingEntered));
        }

        /// <summary>The motorbike drives in. It is heard again when it leaves, see <see cref="Tick"/>.</summary>
        public void CourierArriving(in DeliveryTrip trip, List<SoundCall> into)
        {
            _departures.Add(trip.LeaveAt);
            into.Add(new SoundCall(SoundId.BikeArrives));
        }

        /// <summary>Call once in each frame.</summary>
        public void Tick(double gameTime, List<SoundCall> into)
        {
            for (int i = _departures.Count - 1; i >= 0; i--)
            {
                if (gameTime < _departures[i]) continue;

                if (gameTime - _departures[i] <= MostDelay) into.Add(new SoundCall(SoundId.BikeLeaves));
                _departures.RemoveAt(i);
            }
        }

        /// <summary>A unit flies to the shelf: a note one step higher than the last, and its material.</summary>
        public void ItemFlew(string goodId, double gameTime, List<SoundCall> into)
        {
            into.Add(new SoundCall(SoundId.ItemFlew, _run.NextStep(gameTime)));
            into.Add(new SoundCall(MaterialSound(goodId)));
        }

        /// <summary>A box is put down. The same sound as one from the courier, but softer.</summary>
        public void BoxDropped(List<SoundCall> into) =>
            into.Add(new SoundCall(SoundId.BoxLanded, extraDb: _tuning.Value.QuietDb));

        /// <summary>A unit that fell from a shelf touched the floor.</summary>
        /// <param name="goodId">What fell.</param>
        /// <param name="into">The sounds are added here.</param>
        /// <example><code>router.UnitFell("good_candy", calls);</code></example>
        public void UnitFell(string goodId, List<SoundCall> into) => into.Add(new SoundCall(MaterialSound(goodId)));

        /// <summary>A customer takes a unit: its material, softer.</summary>
        public void ItemTaken(string goodId, List<SoundCall> into) =>
            into.Add(new SoundCall(MaterialSound(goodId), extraDb: _tuning.Value.QuietDb));

        /// <summary>The light at nightfall and the rooster at dawn. Nothing after loading or a long absence.</summary>
        public void PhaseChanged(in PhaseChange change, List<SoundCall> into)
        {
            if (change.Instant) return;

            if (change.To == DayPhase.Night) into.Add(new SoundCall(SoundId.LightsOn));
            if (change.From == DayPhase.Night && change.To == DayPhase.Morning) into.Add(new SoundCall(SoundId.Rooster));
        }

        /// <summary>The scanner always beeps on the same note, and softer in the hand of a helper.</summary>
        public void ItemScanned(bool isByHelper, List<SoundCall> into) =>
            into.Add(new SoundCall(SoundId.Scan, ScanStep, isByHelper ? _tuning.Value.QuietDb : 0f));

        /// <summary>The bell, higher for each customer in a row, and then the coins.</summary>
        public void Paid(int streak, List<SoundCall> into)
        {
            into.Add(new SoundCall(SoundId.Paid, Math.Max(Math.Min(streak - 1, _checkout.Value.StreakCap), 0)));
            into.Add(new SoundCall(SoundId.TillCoins, delay: _tuning.Value.CoinDelay));
        }

        /// <summary>Only a refund. Every other change of the money has a sound of its own.</summary>
        public void BalanceChanged(in MoneyChange change, List<SoundCall> into)
        {
            if (change.Reason == MoneyReason.Refund) into.Add(new SoundCall(SoundId.Coin));
        }

        /// <summary>A piece turns, or cannot.</summary>
        public void Rotated(bool isRejected, List<SoundCall> into) =>
            into.Add(new SoundCall(isRejected ? SoundId.Rejected : SoundId.DecorRotated));

        /// <summary>A step of the guide is done.</summary>
        public void GuideStepDone(List<SoundCall> into) => into.Add(new SoundCall(SoundId.GuideStepDone, GuideStep));

        /// <summary>The player opened a pack.</summary>
        public void PackOpened(List<SoundCall> into)
        {
            for (int i = 0; i < PackSteps.Length; i++)
            {
                into.Add(new SoundCall(SoundId.PackOpened, PackSteps[i], delay: i * PackBeat));
            }
        }

        // A good without a material sounds like shiny paper. The check of the catalog warns about it.
        private SoundId MaterialSound(string goodId) => _materialOf(goodId) switch
        {
            SoundMaterial.Can => SoundId.MaterialCan,
            SoundMaterial.SnackBag => SoundId.MaterialSnackBag,
            SoundMaterial.Candy => SoundId.MaterialCandy,
            _ => SoundId.MaterialWrapper,
        };
    }

    /// <summary>Finds the steps of a customer from its walk. There is no event for them.</summary>
    /// <example><code>if (CustomerSteps.IsStep(before, customer.StepPhase, customer.IsMoving)) PlayStep();</code></example>
    public static class CustomerSteps
    {
        /// <summary>True when a foot came down between two frames. The body is on the ground at whole numbers.</summary>
        public static bool IsStep(float before, float now, bool isMoving) =>
            isMoving && now > before && MathF.Floor(now) > MathF.Floor(before);
    }
}
