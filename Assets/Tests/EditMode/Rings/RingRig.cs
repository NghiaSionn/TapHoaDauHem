using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Cameras;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Rings
{
    /// <summary>
    /// The seven spots of the MVP with a real clock and a shopkeeper that the test moves. It writes down each event
    /// with what the lists say at that moment. The delivery ring is 10 m to the right, so only the shelves overlap.
    /// </summary>
    /// <example><code>
    /// var rig = new RingRig();
    /// rig.Stand(RingRig.Counter, 0.55f);
    /// CollectionAssert.AreEqual(new[] { "Entered spot_counter" }, rig.Take());
    /// </code></example>
    internal sealed class RingRig
    {
        public const string Counter = "spot_counter";
        public const string Computer = "spot_computer";
        public const string Delivery = "spot_delivery";
        public const string Noodle = "spot_shelf_noodle";
        public const string Soda = "spot_shelf_soda";

        /// <summary>A step that adds up without a rounding error.</summary>
        public const float Step = 0.0625f;

        public static readonly SpotDef[] Defs =
        {
            // Not in the order of the IDs, so a tie shows which rule decides.
            new SpotDef(Soda, SpotKind.Shelf, new Vector2(1.1f, 10f)),
            new SpotDef(Noodle, SpotKind.Shelf, new Vector2(0f, 10f)),
            new SpotDef(Counter, SpotKind.Counter, new Vector2(0f, 0f)),
            new SpotDef(Computer, SpotKind.Computer, new Vector2(-10f, 0f)),
            new SpotDef(Delivery, SpotKind.Delivery, new Vector2(10f, 0f)),
        };

        private readonly List<string> _events = new List<string>();

        public RingRig(bool isLoaded = true, params SpotDef[] spots)
        {
            Saves.IsLoaded = isLoaded;
            Clock = new GameClock(
                new FakeTuned<ClockTuning>(ClockSamples.Tuning()), new JsonUtilityJson(), Log);
            Shopkeeper.Position = new Vector2(100f, 100f);
            Rings = new InteractionRings(spots.Length > 0 ? spots : Defs, Shopkeeper, Clock, Saves, Tuning, Log);
            Rings.Entered += spot => Write("Entered", spot);
            Rings.Activated += spot => Write("Activated", spot);
            Rings.Exited += spot => Write("Exited", spot);
        }

        public FakeLog Log { get; } = new FakeLog();

        public FakeSaveService Saves { get; } = new FakeSaveService();

        public FakeShopkeeper Shopkeeper { get; } = new FakeShopkeeper();

        public GameClock Clock { get; }

        public FakeTuned<InteractionTuning> Tuning { get; } = new FakeTuned<InteractionTuning>(Numbers());

        public InteractionRings Rings { get; }

        public static InteractionTuning Numbers(
            float counter = 0.6f, float computer = 0.55f, float delivery = 0.95f, float shelf = 1.1f,
            float exitMargin = 0.1f, float stillTime = 0.25f) =>
            new InteractionTuning(counter, computer, delivery, shelf, exitMargin, stillTime);

        /// <summary>Puts the shopkeeper this far to the right of a spot, without a frame.</summary>
        public void Place(string spotId, float distance) =>
            Shopkeeper.Position = Defs.Single(def => def.Id == spotId).Center + new Vector2(distance, 0f);

        /// <summary>The same, then frames with the shopkeeper standing.</summary>
        public void Stand(string spotId, float distance, int frames = 1)
        {
            Place(spotId, distance);
            Tick(frames);
        }

        /// <summary>Runs frames of <see cref="Step"/> seconds.</summary>
        public void Tick(int frames = 1, bool isMoving = false)
        {
            Shopkeeper.IsMoving = isMoving;
            for (int i = 0; i < frames; i++) Rings.Tick(Step);
        }

        /// <summary>Stops the clock for one frame and lets it go on for one.</summary>
        public void LockAndUnlock(PauseReason reason = PauseReason.Decor)
        {
            Clock.AddPause(reason);
            Tick();
            Clock.RemovePause(reason);
            Tick();
        }

        /// <summary>
        /// Returns the events since the last call and forgets them. Each is its name and the spot, with "by lock" when
        /// the shopkeeper did not walk.
        /// </summary>
        public string[] Take()
        {
            string[] events = _events.ToArray();
            _events.Clear();
            return events;
        }

        // The lists must be right already when a listener reads them.
        private void Write(string name, SpotEvent spot)
        {
            bool shouldBeInside = name != "Exited";
            if (Rings.InsideSpots.Contains(spot.SpotId) != shouldBeInside) _events.Add("WRONG LIST");
            if (name == "Activated" && !Rings.IsActivated(spot.SpotId)) _events.Add("WRONG STATE");
            if (name == "Exited" && Rings.IsActivated(spot.SpotId)) _events.Add("WRONG STATE");
            if (Defs.Any(def => def.Id == spot.SpotId && def.Kind != spot.Kind)) _events.Add("WRONG KIND");
            _events.Add($"{name} {spot.SpotId}{(spot.CausedByLock ? " by lock" : "")}");
        }
    }
}
