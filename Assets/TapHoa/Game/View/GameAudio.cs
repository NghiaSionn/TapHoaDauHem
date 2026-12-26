using System;
using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>Everything the sound listens to. All of it belongs to the game root.</summary>
    /// <example><code>var game = new AudibleGame { Clock = clock, Wallet = wallet };</code></example>
    public sealed class AudibleGame
    {
        /// <summary>Steps.</summary>
        public IShopkeeper Shopkeeper { get; set; }

        /// <summary>Rings on the floor.</summary>
        public IInteractionRings Rings { get; set; }

        /// <summary>The courier and the boxes at the door.</summary>
        public IOrdering Ordering { get; set; }

        /// <summary>Boxes in the hands.</summary>
        public ICarryStack Carry { get; set; }

        /// <summary>Units on the shelves.</summary>
        public IShelves Shelves { get; set; }

        /// <summary>Packs that the player opens.</summary>
        public IUnlocks Unlocks { get; set; }

        /// <summary>The bigger shop.</summary>
        public TierShop Tiers { get; set; }

        /// <summary>The day.</summary>
        public IGameClock Clock { get; set; }

        /// <summary>Customers and their steps.</summary>
        public ICustomersRead Customers { get; set; }

        /// <summary>Goods that fell from a shelf.</summary>
        public FallenGoods Fallen { get; set; }

        /// <summary>What guests drop on the floor.</summary>
        public Litter Litter { get; set; }

        /// <summary>Who comes at night for a few units.</summary>
        public Thief Thief { get; set; }

        /// <summary>The guests who eat in the shop.</summary>
        public EatIn EatIn { get; set; }

        /// <summary>The shopping baskets.</summary>
        public Baskets Baskets { get; set; }

        /// <summary>The signs where guests pay alone.</summary>
        public QrPay QrPay { get; set; }

        /// <summary>What the tapped guest thinks.</summary>
        public GuestThoughts Thoughts { get; set; }

        /// <summary>The loudspeaker.</summary>
        public StreetCall Call { get; set; }

        /// <summary>The days of the festivals.</summary>
        public Festivals Festivals { get; set; }

        /// <summary>The tricks of the funny guests.</summary>
        public ITrickRead Tricks { get; set; }

        /// <summary>The till.</summary>
        public ICheckout Checkout { get; set; }

        /// <summary>Refunds.</summary>
        public IWallet Wallet { get; set; }

        /// <summary>The computer panel.</summary>
        public ComputerPanel Panel { get; set; }

        /// <summary>The photos. Sharing may fail.</summary>
        public PhotoViewer Photos { get; set; }

        /// <summary>The card of the gift machine.</summary>
        public GiftScreen Gifts { get; set; }

        /// <summary>The level of the shop.</summary>
        public IShopLevel Level { get; set; }

        /// <summary>The cups of the goods.</summary>
        public ITrophies Trophies { get; set; }

        /// <summary>The book of the shop, with the door.</summary>
        public ShopBook Book { get; set; }

        /// <summary>The money book.</summary>
        public LedgerScreen Ledger { get; set; }

        /// <summary>The favours for the neighbours.</summary>
        public IErrands Errands { get; set; }

        /// <summary>Bought decor.</summary>
        public IDecorShop DecorShop { get; set; }

        /// <summary>In and out of the decorate view.</summary>
        public IDecorSession DecorSession { get; set; }

        /// <summary>What the player does with the decor.</summary>
        public IDecorateMode DecorateMode { get; set; }

        /// <summary>The decorate button.</summary>
        public HudView Hud { get; set; }

        /// <summary>The "+N" that reaches the money.</summary>
        public MoneyDisplay Money { get; set; }

        /// <summary>Notices.</summary>
        public NoticeQueue Notices { get; set; }

        /// <summary>Steps of the guide.</summary>
        public IGuideProgress Guide { get; set; }

        /// <summary>Where a place is on the screen.</summary>
        public ICameraView Camera { get; set; }

        /// <summary>The width of the screen.</summary>
        public IScreenMetrics Screen { get; set; }

        /// <summary>How loud the player wants it.</summary>
        public Settings Settings { get; set; }

        /// <summary>The settings screen.</summary>
        public SettingsScreen SettingsScreen { get; set; }

        /// <summary>Its own numbers, so the sound never changes what customers do.</summary>
        public IRandom Random { get; set; }

        /// <summary>The material of a good.</summary>
        public Func<string, SoundMaterial> MaterialOf { get; set; }

        /// <summary>The boxes at the door.</summary>
        public IReadOnlyList<NVector2> BoxSpots { get; set; }

        /// <summary>The numbers of the sound.</summary>
        public ITuned<AudioTuning> Tuning { get; set; }

        /// <summary>The time to go to the decorate view.</summary>
        public ITuned<SharedTuning> Shared { get; set; }

        /// <summary>The highest note of the till.</summary>
        public ITuned<CheckoutTuning> CheckoutTuning { get; set; }

        /// <summary>The factor for the night.</summary>
        public ITuned<CustomerTuning> CustomerTuning { get; set; }
    }

    /// <summary>
    /// The only place that plays sound: it hears the events of the game and lets the rules in Logic decide what they
    /// sound like. Rules: design/gdd/asmr-audio.md and ADR-0011.
    /// </summary>
    /// <remarks>A sound starts in the frame of its event. It never changes the game.</remarks>
    /// <example><code>gameAudio.Bind(new AudibleGame { Clock = clock });</code></example>
    public sealed class GameAudio : GameView, IAudioClock
    {
        // The mixer clicks when a level is written again and again for nothing. In dB.
        private const float SmallestStep = 0.01f;

        private static readonly string[] LevelNames = { "SfxVolume", "UiVolume", "AlleyVolume", "MusicVolume" };

        [SerializeField, Tooltip("Every clip, and the mixer.")]
        private SoundBankAsset _bank;

        private readonly List<Action> _removals = new List<Action>();
        // More customers than there ever are. The table does not grow in the middle of a frame.
        private const int MostWalks = 16;

        private readonly List<SoundCall> _calls = new List<SoundCall>(4);
        private readonly Dictionary<int, float> _walks = new Dictionary<int, float>(MostWalks);
        private readonly float[] _written = new float[LevelNames.Length];

        private AudibleGame _game;
        private MixLevels _levels;
        private SoundRouter _router;
        private AlleyPicker _alleyPicker;
        private VoicePlayer _voices;
        private LayerPlayer _alley;
        private LayerPlayer _music;
        private bool _isDeviceChanged;

        /// <summary>False when the sound bank is missing.</summary>
        public bool HasAllParts => _bank != null;

        /// <inheritdoc/>
        public double DspTime => AudioSettings.dspTime;

        /// <summary>
        /// Starts to listen. Call it when the game is loaded, or every restored unit would make a sound.
        /// </summary>
        public void Bind(AudibleGame game)
        {
            _game = game;

            // It is static, so it may still be on after an error in the background and a reload.
            AudioListener.pause = false;
            _levels = new MixLevels(
                game.Tuning, game.Shared, game.Settings.MusicGain, game.Settings.SoundGain);
            _levels.StartFadeIn(game.Tuning.Value.LoadFade);
            _router = new SoundRouter(game.Tuning, game.CheckoutTuning, game.MaterialOf);
            _alleyPicker = new AlleyPicker(
                _bank.GetAlleySounds(DayPhase.Morning), _bank.GetAlleySounds(DayPhase.Afternoon),
                _bank.GetAlleySounds(DayPhase.Night), game.Random, game.Tuning, game.CustomerTuning);
            _voices = new VoicePlayer(gameObject, _bank, _levels, this, game.Random, game.Tuning);
            _alley = new LayerPlayer(gameObject, _bank.AlleyLoops, _bank.GetGroup(SoundGroup.Alley));
            _music = new LayerPlayer(gameObject, _bank.Music, _bank.GetGroup(SoundGroup.Music));
            ForgetLevels();
            ListenToShop();
            ListenToGoods();
            ListenToCustomers();
            ListenToDecorating();
            ListenToScreens();
            AudioSettings.OnAudioConfigurationChanged += OnDeviceChanged;
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_game == null) return;

            AudioSettings.OnAudioConfigurationChanged -= OnDeviceChanged;
            foreach (Action remove in _removals) remove();
            _removals.Clear();
            AudioListener.pause = false;
            _game = null;
        }

        /// <summary>
        /// The app goes to the background: every sound stops at once. Call it before anything that takes time.
        /// </summary>
        /// <example><code>gameAudio.Suspend();</code></example>
        public void Suspend()
        {
            _voices.Suspend();
            AudioListener.pause = true;
        }

        /// <summary>The app is back: the alley and the music come in again.</summary>
        /// <example><code>gameAudio.Resume();</code></example>
        public void Resume()
        {
            _levels.StartFadeIn(_game.Tuning.Value.ReturnFade);

            // The mixer still has the level from before, which would be heard until the next frame.
            WriteLevels();
            _voices.Resume();
            AudioListener.pause = false;
        }

        /// <summary>Moves the levels and the background on. Call it last of all views.</summary>
        /// <example><code>gameAudio.LateTick(time.RealDelta);</code></example>
        public void LateTick(float realDelta)
        {
            if (_isDeviceChanged) Restart();

            _levels.Tick(
                new MixFlags(
                    _game.Panel.IsOpen, _game.DecorSession.IsActive, _game.Settings.MusicGain,
                    _game.Settings.SoundGain), realDelta);
            WriteLevels();

            float blend = Ease.Smooth(_game.Clock.PhaseBlend);
            _alley.Tick(_game.Clock.Phase, blend, DspTime, _levels.IsMuted(SoundGroup.Alley));
            _music.Tick(_game.Clock.Phase, blend, DspTime, _levels.IsMuted(SoundGroup.Music));

            _router.Tick(_game.Clock.GameTime, Start());
            Finish(DoorPan());
            if (_alleyPicker.TryNext(_game.Clock.GameTime, _game.Clock.Phase, out SoundId id, out float pan))
            {
                _voices.Play(new SoundCall(id), pan);
            }

            PlayCustomerSteps();
        }

        private void ListenToShop()
        {
            On(h => _game.Shopkeeper.Footstep += h, h => _game.Shopkeeper.Footstep -= h,
                () => Play(SoundId.ShopkeeperStep, PanOf(_game.Shopkeeper.Position)));
            On(h => _game.Shopkeeper.Stopped += h, h => _game.Shopkeeper.Stopped -= h,
                () => Play(SoundId.ShopkeeperStop, PanOf(_game.Shopkeeper.Position)));
            On<SpotEvent>(h => _game.Rings.Entered += h, h => _game.Rings.Entered -= h,
                spot =>
                {
                    _router.SpotEntered(spot.Kind, spot.CausedByLock, Start());
                    Finish(0f);
                });
            On<DeliveryTrip>(h => _game.Ordering.CourierArriving += h, h => _game.Ordering.CourierArriving -= h,
                trip =>
                {
                    _router.CourierArriving(trip, Start());
                    Finish(DoorPan());
                });
            On<DoorBoxInfo>(h => _game.Ordering.BoxLanded += h, h => _game.Ordering.BoxLanded -= h,
                box => Play(SoundId.BoxLanded, DoorPan()));
            On<OrderPlacedInfo>(h => _game.Ordering.OrderPlaced += h, h => _game.Ordering.OrderPlaced -= h,
                order => Play(SoundId.Bought, 0f));
        }

        private void ListenToGoods()
        {
            On<BoxPickedInfo>(h => _game.Carry.BoxPickedUp += h, h => _game.Carry.BoxPickedUp -= h,
                box => Play(SoundId.BoxPickedUp, PanOf(_game.Shopkeeper.Position)));
            On<ItemFlewInfo>(h => _game.Carry.ItemFlew += h, h => _game.Carry.ItemFlew -= h, OnItemFlew);
            On<BoxEmptiedInfo>(h => _game.Carry.BoxEmptied += h, h => _game.Carry.BoxEmptied -= h,
                box => Play(SoundId.BoxEmptied, PanOf(_game.Shopkeeper.Position)));
            On<BoxDroppedInfo>(h => _game.Carry.BoxDropped += h, h => _game.Carry.BoxDropped -= h,
                box =>
                {
                    _router.BoxDropped(Start());
                    Finish(PanOf(_game.Shopkeeper.Position));
                });
            On<string>(h => _game.Carry.ReturnRejected += h, h => _game.Carry.ReturnRejected -= h,
                goodId => Play(SoundId.Rejected, 0f));
            On<string>(h => _game.Shelves.FullLanded += h, h => _game.Shelves.FullLanded -= h,
                shelfId => Play(SoundId.ShelfFull, ShelfPan(shelfId)));
            On<ShelfTaken>(h => _game.Shelves.Taken += h, h => _game.Shelves.Taken -= h,
                taken =>
                {
                    _router.ItemTaken(FindShelf(taken.ShelfId)?.GoodId, Start());
                    Finish(ShelfPan(taken.ShelfId));
                });
            On<ShelfGoodChanged>(h => _game.Shelves.GoodChanged += h, h => _game.Shelves.GoodChanged -= h,
                changed => Play(SoundId.ShelfChanged, ShelfPan(changed.ShelfId)));
            On<PhaseChange>(h => _game.Clock.PhaseChanged += h, h => _game.Clock.PhaseChanged -= h, OnPhaseChanged);
        }

        private void ListenToCustomers()
        {
            On<int>(h => _game.Customers.CustomerEntered += h, h => _game.Customers.CustomerEntered -= h,
                id => Play(SoundId.CustomerEntered, CustomerPan(id)));
            On<ShrugInfo>(h => _game.Customers.Shrugged += h, h => _game.Customers.Shrugged -= h,
                shrug => Play(SoundId.Shrug, CustomerPan(shrug.CustomerId)));
            On<HeartInfo>(h => _game.Customers.HeartShown += h, h => _game.Customers.HeartShown -= h,
                heart => Play(SoundId.Heart, CustomerPan(heart.CustomerId)));
            On<int>(h => _game.Tricks.TrickShown += h, h => _game.Tricks.TrickShown -= h,
                id => Play(SoundId.DecorLifted, CustomerPan(id)));
            On<CustomerLeftInfo>(h => _game.Customers.CustomerLeft += h, h => _game.Customers.CustomerLeft -= h,
                left => _walks.Remove(left.CustomerId));
            On<FallenUnitInfo>(h => _game.Fallen.Landed += h, h => _game.Fallen.Landed -= h,
                unit =>
                {
                    _router.UnitFell(unit.GoodId, Start());
                    Finish(PanOf(unit.Place));
                });
            On<FallenUnitInfo>(h => _game.Fallen.PickedUp += h, h => _game.Fallen.PickedUp -= h,
                unit =>
                {
                    _router.ItemFlew(unit.GoodId, _game.Clock.GameTime, Start());
                    Finish(PanOf(unit.Place));
                });
            On<LitterPiece>(h => _game.Litter.Dropped += h, h => _game.Litter.Dropped -= h,
                piece => Play(SoundId.LitterDropped, PanOf(piece.Place)));
            On<LitterPiece>(h => _game.Litter.Swept += h, h => _game.Litter.Swept -= h,
                piece => Play(SoundId.Swept, PanOf(piece.Place)));
            On<System.Numerics.Vector2>(h => _game.Thief.Entered += h, h => _game.Thief.Entered -= h,
                place => Play(SoundId.ThiefCame, PanOf(place)));
            On<System.Numerics.Vector2>(h => _game.EatIn.SatDown += h, h => _game.EatIn.SatDown -= h,
                place => Play(SoundId.Slurp, PanOf(place)));
            On<System.Numerics.Vector2>(h => _game.Baskets.Taken += h, h => _game.Baskets.Taken -= h,
                place => Play(SoundId.DecorLifted, PanOf(place)));
            On<System.Numerics.Vector2>(h => _game.QrPay.Scanned += h, h => _game.QrPay.Scanned -= h,
                place => Play(SoundId.Press, PanOf(place)));
            On(h => _game.Thoughts.Asked += h, h => _game.Thoughts.Asked -= h, () => Play(SoundId.DecorLifted, 0f));
            On<EatenInfo>(h => _game.EatIn.Eaten += h, h => _game.EatIn.Eaten -= h,
                meal =>
                {
                    if (meal.Added > 0) Play(SoundId.Coin, PanOf(meal.Place));
                });
            On<System.Numerics.Vector2>(h => _game.Call.Started += h, h => _game.Call.Started -= h,
                place => Play(SoundId.StreetCall, PanOf(place)));
            On<CelebratedInfo>(h => _game.Festivals.Celebrated += h, h => _game.Festivals.Celebrated -= h,
                day =>
                {
                    _router.PackOpened(Start());
                    Finish(0f);
                });
            On<ThiefEndInfo>(h => _game.Thief.Caught += h, h => _game.Thief.Caught -= h,
                end => Play(SoundId.ThiefCaught, PanOf(end.Place)));
            On<ThiefEndInfo>(h => _game.Thief.Escaped += h, h => _game.Thief.Escaped -= h,
                end =>
                {
                    if (end.Units > 0) Play(SoundId.ThiefEscaped, PanOf(end.Place));
                });
            On<ItemScannedInfo>(h => _game.Checkout.ItemScanned += h, h => _game.Checkout.ItemScanned -= h,
                item =>
                {
                    if (item.IsBySign) return;

                    _router.ItemScanned(item.IsByHelper, Start());
                    Finish(CustomerPan(item.CustomerId));
                });
            On<PaidInfo>(h => _game.Checkout.Paid += h, h => _game.Checkout.Paid -= h,
                paid =>
                {
                    if (paid.IsBySign)
                    {
                        Play(SoundId.TingTing, PanOf(paid.Position));
                        return;
                    }

                    _router.Paid(paid.Streak, Start());
                    Finish(PanOf(paid.Position));
                });
            On<MoneyChange>(h => _game.Wallet.BalanceChanged += h, h => _game.Wallet.BalanceChanged -= h,
                OnBalanceChanged);
        }

        private void ListenToDecorating()
        {
            On(h => _game.DecorSession.Entered += h, h => _game.DecorSession.Entered -= h,
                () => Play(SoundId.DecorateEntered, 0f));
            On(h => _game.DecorSession.Exited += h, h => _game.DecorSession.Exited -= h,
                () => Play(SoundId.DecorateExited, 0f));
            On<string>(h => _game.DecorateMode.ItemLifted += h, h => _game.DecorateMode.ItemLifted -= h,
                id => Play(SoundId.DecorLifted, 0f));
            On<DecorDroppedInfo>(h => _game.DecorateMode.DecorDropped += h, h => _game.DecorateMode.DecorDropped -= h,
                drop => Play(SoundId.DecorDropped, 0f));
            On<DropRejectedInfo>(h => _game.DecorateMode.DropRejected += h, h => _game.DecorateMode.DropRejected -= h,
                drop => Play(SoundId.Rejected, 0f));
            On<RotateInfo>(h => _game.DecorateMode.Rotated += h, h => _game.DecorateMode.Rotated -= h,
                turn =>
                {
                    _router.Rotated(turn.IsRejected, Start());
                    Finish(0f);
                });
            On<string>(h => _game.DecorateMode.DecorPutAway += h, h => _game.DecorateMode.DecorPutAway -= h,
                id => Play(SoundId.DecorPutAway, 0f));
            On<DecorSoldInfo>(h => _game.DecorateMode.DecorSold += h, h => _game.DecorateMode.DecorSold -= h,
                sale => Play(SoundId.TillCoins, 0f));
        }

        private void ListenToScreens()
        {
            On<PanelTab>(h => _game.Panel.Opened += h, h => _game.Panel.Opened -= h,
                tab => Play(SoundId.PanelOpened, 0f));
            On<PanelTab>(h => _game.Panel.TabChanged += h, h => _game.Panel.TabChanged -= h,
                tab => Play(SoundId.TabChanged, 0f));
            On<PanelCellInfo>(h => _game.Panel.CellPressed += h, h => _game.Panel.CellPressed -= h,
                cell => Play(SoundId.Press, 0f));
            On<PanelRejectInfo>(h => _game.Panel.Rejected += h, h => _game.Panel.Rejected -= h,
                reject => Play(SoundId.Rejected, 0f));
            On(h => _game.Photos.ShareFailed += h, h => _game.Photos.ShareFailed -= h,
                () => Play(SoundId.Rejected, 0f));
            On(h => _game.Settings.Changed += h, h => _game.Settings.Changed -= h, () => Play(SoundId.Press, 0f));
            On(h => _game.SettingsScreen.PageChanged += h, h => _game.SettingsScreen.PageChanged -= h,
                () => Play(SoundId.TabChanged, 0f));
            On<string>(h => _game.Panel.DecorReachedButton += h, h => _game.Panel.DecorReachedButton -= h,
                id => Play(SoundId.DecorArrived, 0f));
            On<string>(h => _game.Unlocks.PackOpened += h, h => _game.Unlocks.PackOpened -= h,
                id =>
                {
                    _router.PackOpened(Start());
                    Finish(0f);
                });
            On(h => _game.Tiers.Raised += h, h => _game.Tiers.Raised -= h,
                () =>
                {
                    _router.PackOpened(Start());
                    Finish(0f);
                });
            On<GiftPage>(h => _game.Gifts.PageChanged += h, h => _game.Gifts.PageChanged -= h,
                page =>
                {
                    if (page == GiftPage.Opened && _game.Gifts.Gift.IsNew)
                    {
                        _router.PackOpened(Start());
                        Finish(0f);
                    }
                    else if (page == GiftPage.Opened) Play(SoundId.DecorArrived, 0f);
                    else if (page == GiftPage.Turning) Play(SoundId.ShelfChanged, 0f);
                    else if (page == GiftPage.Ready) Play(SoundId.PanelOpened, 0f);
                });
            On<GiftAnswer>(h => _game.Gifts.Rejected += h, h => _game.Gifts.Rejected -= h,
                answer => Play(SoundId.Rejected, 0f));
            On<int>(h => _game.Level.LevelUp += h, h => _game.Level.LevelUp -= h,
                level =>
                {
                    _router.GuideStepDone(Start());
                    Finish(0f);
                });
            On<CupWonInfo>(h => _game.Trophies.Won += h, h => _game.Trophies.Won -= h,
                win =>
                {
                    _router.GuideStepDone(Start());
                    Finish(0f);
                });
            On<BookPage>(h => _game.Book.PageChanged += h, h => _game.Book.PageChanged -= h,
                page =>
                {
                    if (page == BookPage.Met)
                    {
                        _router.PackOpened(Start());
                        Finish(0f);
                    }
                    else if (page == BookPage.Knocking) Play(SoundId.ShelfChanged, 0f);
                    else if (page == BookPage.Open) Play(SoundId.PanelOpened, 0f);
                });
            On(h => _game.Ledger.OpenChanged += h, h => _game.Ledger.OpenChanged -= h, () =>
            {
                if (_game.Ledger.IsOpen) Play(SoundId.PanelOpened, 0f);
            });
            On<KnockAnswer>(h => _game.Book.Rejected += h, h => _game.Book.Rejected -= h,
                answer => Play(SoundId.Rejected, 0f));
            On<bool>(h => _game.Errands.Finished += h, h => _game.Errands.Finished -= h,
                isTicket =>
                {
                    _router.GuideStepDone(Start());
                    Finish(0f);
                });
            On<string>(h => _game.DecorShop.DecorBought += h, h => _game.DecorShop.DecorBought -= h,
                id => Play(SoundId.Bought, 0f));
            On(h => _game.Hud.DecoratePressed += h, h => _game.Hud.DecoratePressed -= h, () => Play(SoundId.Press, 0f));
            On(h => _game.Money.Arrived += h, h => _game.Money.Arrived -= h, () => Play(SoundId.Coin, 0f));
            On(h => _game.Notices.Shown += h, h => _game.Notices.Shown -= h, () => Play(SoundId.Notice, 0f));
            On<int>(h => _game.Guide.StepDone += h, h => _game.Guide.StepDone -= h,
                step =>
                {
                    _router.GuideStepDone(Start());
                    Finish(0f);
                });
        }

        private void On(Action<Action> add, Action<Action> remove, Action handler)
        {
            add(handler);
            _removals.Add(() => remove(handler));
        }

        private void On<T>(Action<Action<T>> add, Action<Action<T>> remove, Action<T> handler)
        {
            add(handler);
            _removals.Add(() => remove(handler));
        }

        private void OnItemFlew(ItemFlewInfo item)
        {
            _router.ItemFlew(item.GoodId, _game.Clock.GameTime, Start());
            Finish(ShelfPan(item.ShelfId));
        }

        private void OnBalanceChanged(MoneyChange change)
        {
            _router.BalanceChanged(change, Start());
            Finish(0f);
        }

        private void OnPhaseChanged(PhaseChange change)
        {
            _router.PhaseChanged(change, Start());
            Finish(0f);
            if (change.Instant)
            {
                _alley.Rebuild();
                _music.Rebuild();
                return;
            }

            _alley.TurnTo(change.To, DspTime, 0.0);
            _music.TurnTo(change.To, DspTime, 4.0 * 60.0 / _game.Tuning.Value.MusicBpm);
        }

        // Unity calls it from outside the guarded entries of the game root, so it only leaves a note.
        private void OnDeviceChanged(bool wasDeviceChanged) => _isDeviceChanged = true;

        // Nobody promises that a sound lives on after headphones are plugged in.
        private void Restart()
        {
            _isDeviceChanged = false;
            _voices.StopAll();
            ForgetLevels();
            _alley.Rebuild();
            _music.Rebuild();
        }

        private void ForgetLevels()
        {
            for (int i = 0; i < _written.Length; i++) _written[i] = float.NaN;
        }

        private void WriteLevels()
        {
            if (_bank.Mixer == null) return;

            for (int i = 0; i < _written.Length; i++)
            {
                float level = _levels.Db((SoundGroup)i);
                if (Mathf.Abs(level - _written[i]) <= SmallestStep) continue;

                _bank.Mixer.SetFloat(LevelNames[i], level);
                _written[i] = level;
            }
        }

        private void PlayCustomerSteps()
        {
            IReadOnlyList<CustomerInfo> all = _game.Customers.All;
            for (int i = 0; i < all.Count; i++)
            {
                CustomerInfo customer = all[i];
                _walks.TryGetValue(customer.Id, out float before);
                _walks[customer.Id] = customer.StepPhase;
                if (CustomerSteps.IsStep(before, customer.StepPhase, customer.IsMoving))
                {
                    Play(SoundId.CustomerStep, PanOf(customer.Position));
                }
            }
        }

        // The router writes its calls between these two.
        private List<SoundCall> Start()
        {
            _calls.Clear();
            return _calls;
        }

        private void Finish(float pan) => _voices.Play(_calls, pan);

        private void Play(SoundId id, float pan) => _voices.Play(new SoundCall(id), pan);

        // Left of the screen is left. Loudness never changes: the shop is small and the camera is near.
        private float PanOf(NVector2 floor)
        {
            float x = _game.Camera.FloorToScreen(floor, 0f).X / _game.Screen.SizePixels.X;
            return Mathf.Clamp((x - 0.5f) * 2f, -1f, 1f) * _game.Tuning.Value.ShopPan;
        }

        private float DoorPan() => _game.BoxSpots.Count == 0 ? 0f : PanOf(_game.BoxSpots[0]);

        private float ShelfPan(string shelfId)
        {
            ShelfInfo shelf = FindShelf(shelfId);
            return shelf == null ? 0f : PanOf(shelf.PickSpot);
        }

        private float CustomerPan(int customerId)
        {
            IReadOnlyList<CustomerInfo> all = _game.Customers.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == customerId) return PanOf(all[i].Position);
            }

            return 0f;
        }

        private ShelfInfo FindShelf(string shelfId)
        {
            IReadOnlyList<ShelfInfo> all = _game.Shelves.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == shelfId) return all[i];
            }

            return null;
        }
    }
}
