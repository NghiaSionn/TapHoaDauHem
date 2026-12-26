using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TapHoa.Game.App
{
    /// <summary>
    /// The only MonoBehaviour that creates rule systems. It wires them through constructors, ticks them in a
    /// fixed order in Update and updates the views in LateUpdate. Rules: ADR-0001, sections 2 and 3.
    /// Order 100 puts it after uGUI's EventSystem (-1000), so button commands finish before the Tick of the
    /// same frame. It is also the only place that reads the engine's time, and gives it out as
    /// <see cref="IRealTime"/> (ADR-0002, section 1). Main thread only.
    /// </summary>
    /// <example><code>
    /// // The scene holds one GameRoot. Views get it at Bind as an ICommandRunner:
    /// _payButton.Bind(_checkout, this);
    /// </code></example>
    [DefaultExecutionOrder(100)]
    public class GameRoot : MonoBehaviour, ICommandRunner, IRealTime
    {
        private const int TargetFps = 30;

        // Named in the Profiler, to check their time budgets on a phone (ADR-0002, ADR-0008).
        private static readonly ProfilerMarker ClockMarker = new ProfilerMarker("TapHoa.Clock");
        private static readonly ProfilerMarker ShopkeeperMarker = new ProfilerMarker("TapHoa.Shopkeeper");
        private static readonly ProfilerMarker CameraMarker = new ProfilerMarker("TapHoa.CameraRig");

#if UNITY_EDITOR
        /// <summary>
        /// Editor only. A test puts a folder under this name into SessionState to keep the developer's own save
        /// files out of it.
        /// </summary>
        public const string SaveFolderKey = "TapHoa.SaveFolder";

        /// <summary>
        /// Name of the editor session value with the day of a test for the festivals, as "2027-02-06". Empty: today.
        /// </summary>
        /// <example><code>SessionState.SetString(GameRoot.CalendarDayKey, "2027-02-06");</code></example>
        public const string CalendarDayKey = "TapHoa.Tests.CalendarDay";
#endif

        [SerializeField, Tooltip("On the shop camera.")]
        private CameraView _cameraView;

        [SerializeField, Tooltip("Views without a field of their own, also those that start switched off.")]
        private GameView[] _views = Array.Empty<GameView>();

        [SerializeField, Tooltip("Every tuning asset of the game, one for each type of numbers.")]
        private TuningAsset[] _tuningAssets = Array.Empty<TuningAsset>();

        [SerializeField, Tooltip("The list of every item of the game.")]
        private ItemCatalogAsset _catalogAsset;

        [SerializeField, Tooltip("Every shop map of the game, one for each tier.")]
        private ShopMapAsset[] _mapAssets = Array.Empty<ShopMapAsset>();

        [SerializeField, Tooltip("The message shown after an error the game cannot recover from.")]
        private FaultView _faultView;

        [SerializeField, Tooltip("On the root canvas of the UI.")]
        private ScreenMetrics _screenMetrics;

        [SerializeField, Tooltip("The touch surface and the joystick.")]
        private TouchView _touchView;

        [SerializeField, Tooltip("The model of the shopkeeper.")]
        private ShopkeeperView _shopkeeperView;

        [SerializeField, Tooltip("Every shelf of the shop.")]
        private ShelfView[] _shelfViews = Array.Empty<ShelfView>();

        [SerializeField, Tooltip("The shelves that the player can buy and place. Off until there is one.")]
        private ShelfView[] _extraShelfViews = Array.Empty<ShelfView>();

        [SerializeField, Tooltip("The model of one unit of every kind of goods in the catalog.")]
        private GoodModel[] _goodModels = Array.Empty<GoodModel>();

        [SerializeField, Tooltip("Every ring on the floor: counter, computer and delivery place.")]
        private RingView[] _ringViews = Array.Empty<RingView>();

        [SerializeField, Tooltip("The couriers in the alley.")]
        private CourierView _courierView;

        [SerializeField, Tooltip("Every box at the door and in the hands.")]
        private BoxesView _boxesView;

        [SerializeField, Tooltip("Every customer.")]
        private CustomersView _customersView;

        [SerializeField, Tooltip("Who the regulars are, and everything they say.")]
        private RegularsAsset _regularsAsset;

        [SerializeField, Tooltip("Who the funny guests are, what they do and what they say.")]
        private FunnyGuestsAsset _funnyGuestsAsset;

        [SerializeField, Tooltip("What a guest says.")]
        private SpeechBubbleView _speechView;

        [SerializeField, Tooltip("What the tapped guest thinks, on the same canvas.")]
        private ThoughtView _thoughtView;

        [SerializeField, Tooltip("The scanner and the till.")]
        private CheckoutView _checkoutView;

        [SerializeField, Tooltip("The goods that fell from a shelf.")]
        private FallenGoodsView _fallenGoodsView;

        [SerializeField, Tooltip("Every piece of decor in the shop.")]
        private DecorView _decorView;

        [SerializeField, Tooltip("The grid on the floor while decorating.")]
        private DecorGridView _decorGridView;

        [SerializeField, Tooltip("The money and the decorate button.")]
        private HudView _hudView;

        [SerializeField, Tooltip("The computer panel.")]
        private PanelView _panelView;

        [SerializeField, Tooltip("The tray and the buttons of the decorate mode.")]
        private DecorUiView _decorUiView;

        [SerializeField, Tooltip("The arrow that shows a new player what to do.")]
        private GuideArrowView _guideArrowView;

        [SerializeField, Tooltip("Pictures that fly over every other screen.")]
        private FlyView _flyView;

        [SerializeField, Tooltip("Takes the photo of the day.")]
        private PhotoCameraView _photoCameraView;

        [SerializeField, Tooltip("The small photo and the screen with the photos.")]
        private PhotoScreenView _photoScreenView;

        [SerializeField, Tooltip("The sun, the lamp and the sky.")]
        private ShopLighting _shopLighting;

        [SerializeField, Tooltip("The washing across the alley.")]
        private LaundryView _laundryView;

        [SerializeField, Tooltip("Who rides past, the motorbike that comes home, and the cat.")]
        private AlleyView _alleyView;

        [SerializeField, Tooltip("The roof and the wall to the street, which fade when the shopkeeper goes in.")]
        private HouseView _houseView;

        [SerializeField, Tooltip("What is only there in the small or in the big shop.")]
        private ShopSizeView _shopSizeView;

        [SerializeField, Tooltip("Covers the screen while the shop is built again.")]
        private CoverView _coverView;

        [SerializeField, Tooltip("The settings card.")]
        private SettingsView _settingsView;

        [SerializeField, Tooltip("The card of the gift machine.")]
        private GiftView _giftView;

        [SerializeField, Tooltip("What a neighbour asks for, under the money.")]
        private ErrandView _errandView;

        [SerializeField, Tooltip("The level beside the money.")]
        private LevelView _levelView;

        [SerializeField, Tooltip("The book of the shop.")]
        private BookView _bookView;

        [SerializeField, Tooltip("The money of the newest days, behind the money at the top.")]
        private LedgerView _ledgerView;

        [SerializeField, Tooltip("Who helps at the counter, and who sits in front of the shop.")]
        private HelperView _helperView;

        [SerializeField, Tooltip("Who fills the shelves.")]
        private StockerView _stockerView;

        [SerializeField, Tooltip("What guests drop on the floor.")]
        private LitterView _litterView;

        [SerializeField, Tooltip("Whoever sweeps the floor.")]
        private CleanerView _cleanerView;

        [SerializeField, Tooltip("Who comes at night for a few units.")]
        private ThiefView _thiefView;

        [SerializeField, Tooltip("The notes over the loudspeaker.")]
        private CallView _callView;

        [SerializeField, Tooltip("What hangs in the shop at a festival.")]
        private FestivalView _festivalView;

        [SerializeField, Tooltip("What the guests think of the shop.")]
        private StarsView _starsView;

        [SerializeField, Tooltip("The floor, the paint and the signs of the shop.")]
        private ShopLookView _shopLookView;

        [SerializeField, Tooltip("The paint roller and what it opens.")]
        private LookScreenView _lookScreenView;

        [SerializeField, Tooltip("Plays every sound of the game.")]
        private GameAudio _audio;

        private readonly RealTimeCounter _realTime = new RealTimeCounter();

        private ILog _log;
        private EntryGuard _guard;
        private bool _isTimeScaleOff;
        private bool _isFaultHandled;

        // Off in the editor: the game stops there, so the error can be looked at (ADR-0004, section 7).
        private bool _reloadsAfterFault;

        // Created once: a method group passed on every call would allocate every frame.
        private Action _runFrame;
        private Action _runLateFrame;
        private Action _enterBackground;
        private Action _leaveBackground;

        private IWallClock _wallClock;
        private IRandom _gameRandom;
        private IRandom _audioRandom;
        private IRandom _arrivalRandom;
        private IRandom _guestRandom;
        private IRandom _fallRandom;
        private IRandom _alleyRandom;
        private IRandom _tipRandom;
        private IRandom _giftRandom;
        private IRandom _errandRandom;
        private IRandom _helperRandom;
        private IRandom _oldRandom;
        private IRandom _litterRandom;
        private IRandom _thiefRandom;
        private ShopLevel _level;
        private Helpers _helpers;
        private StockHelper _stocker;
        private Trophies _trophies;
        private OrderHelper _orderer;
        private ShopCharm _charm;
        private Litter _litter;
        private CleanHelper _cleaner;
        private Thief _thief;
        private IRandom _eatRandom;
        private IRandom _basketRandom;
        private IRandom _crazeRandom;
        private IRandom _qrRandom;
        private EatIn _eatIn;
        private Baskets _baskets;
        private QrPay _qrPay;
        private GuestThoughts _thoughts;
        private Craze _craze;
        private StreetCall _streetCall;
        private Festivals _festivals;
        private ShopStars _stars;
        private ShopLook _look;
        private OldPackaging _oldPackaging;
        private ShopBook _book;
        private MoneyLedger _ledger;
        private LedgerScreen _ledgerScreen;
        private GiftMachine _gifts;
        private GiftScreen _giftScreen;
        private Errands _errands;
        private AlleyTraffic _alleyTraffic;
        private Settings _settings;
        private SettingsScreen _settingsScreen;
        private int _looksSeed;
        private IJson _json;
        private ItemVisuals _itemVisuals;

        private GameClock _clock;
        private ISaveStorage _storage;
        private SaveService _saveService;
        private IWalletLoad _walletLoad;
        private ShopSize _shopSize;
        private TierShop _tierShop;
        private ExtraShelves _extraShelves;
        private ShelfMovers _shelfMovers;

        // The views of the shelves that the shop has, in the order of the shelves.
        private ShelfView[] _shownShelves = Array.Empty<ShelfView>();
        private int _fixedShelfCount;

        // A test puts its own in: the scene of the test must stay.
        private Action _buildAgain;

        private ShopLayout _layout;
        private IPathfinder _pathfinder;

        private FingerCapture _finger;
        private FloatingStick _stick;
        private DecorSession _decorSession;
        private Shopkeeper _shopkeeper;
        private Unlocks _unlocks;
        private ShelfKinds _shelfKinds;
        private PackShop _packShop;
        private IStockSource[] _stockSources;
        private Shelves _shelves;
        private ShelfSwap _shelfSwap;
        private InteractionRings _rings;
        private Ordering _ordering;
        private CarryStack _carry;
        private Customers _customers;
        private FallenGoods _fallenGoods;
        private SpeechBubble _speech;
        private Regulars _regulars;
        private FunnyGuests _funnyGuests;
        private Checkout _checkout;
        private string _counterSpotId;
        private MoneyRecovery _moneyRecovery;
        private OfflineSales _offlineSales;
        private IReadOnlyList<System.Numerics.Vector2> _boxSpots;
        private CameraRig _cameraRig;
        private DecorShop _decorShop;
        private ComputerPanel _panel;
        private GuideProgress _guide;
        private MoneyDisplay _moneyDisplay;
        private NoticeQueue _notices;
        private PhotoFileStorage _photoStorage;
        private PhotoAlbum _album;
        private PhotoMoment _photoMoment;
        private PhotoViewer _photoViewer;
        private PhotoPictures _photoPictures;
        private DecorScreenLayout _decorScreenLayout;
        private DecorDragInput _dragInput;
        private DecorateMode _decorateMode;
        private BackKey _backKey;

        // Only in a development build.
        private SaveTestSection _saveTest;

        // Kept in memory: a failed save on the way out must not count as a long absence (ADR-0002, section 2).
        private DateTime _backgroundSince;

        private TunedValue[] _tunedValues = Array.Empty<TunedValue>();

        // Set once every field has been checked. Stays empty when nothing was bound.
        private GameView[] _viewsToUnbind = Array.Empty<GameView>();

        /// <summary>
        /// Every item that passed the checks, for the constructor of a system. Read it in
        /// <see cref="Assemble"/>, after the base method. Null before that.
        /// </summary>
        /// <example><code>bool isKnown = Catalog.TryGetGood("good_noodle", out GoodDef noodle);</code></example>
        protected IItemCatalog Catalog { get; private set; }

        /// <summary>
        /// The shop's money, for the constructor of a system. Read it in <see cref="Assemble"/>, after the base
        /// method. Null before that. It holds 0 until the game is loaded.
        /// </summary>
        /// <example><code>_checkout = new Checkout(Wallet);</code></example>
        protected IWallet Wallet { get; private set; }

        /// <summary>
        /// The time of the game world, for the constructor of a system. Read it in <see cref="Assemble"/>, after
        /// the base method. Null before that.
        /// </summary>
        /// <example><code>_ordering = new Ordering(Clock);</code></example>
        protected IGameClock Clock => _clock;

        /// <summary>
        /// Saving, for the constructor of a system and to register its part of the file. Read it in
        /// <see cref="Assemble"/>, after the base method. Null before that. No part has its data yet at that time.
        /// </summary>
        /// <example><code>SaveService.Register(_ordering);</code></example>
        protected ISaveService SaveService => _saveService;

        /// <summary>
        /// The shop grid and its decor, to read, for the constructor of a system. Read it in
        /// <see cref="Assemble"/>, after the base method. Null before that. It has no cell until the game is loaded.
        /// </summary>
        /// <example><code>_customers = new Customers(Layout);</code></example>
        protected IShopLayoutRead Layout => _layout;

        /// <summary>
        /// Finds the way of customers, for the constructor of a system. Read it in <see cref="Assemble"/>, after
        /// the base method. Null before that.
        /// </summary>
        /// <example><code>_customers = new Customers(Layout, Pathfinder);</code></example>
        protected IPathfinder Pathfinder => _pathfinder;

        /// <summary>
        /// Where the shopkeeper is, for the constructor of a system. Read it in <see cref="Assemble"/>, after the base
        /// method. Null before that. It is at the origin until the game is loaded.
        /// </summary>
        /// <example><code>_customers = new Customers(Layout, ShopkeeperState);</code></example>
        protected IShopkeeper ShopkeeperState => _shopkeeper;

        /// <summary>
        /// The goods on the shelves, for the constructor of a system. Read it in <see cref="Assemble"/>, after the base
        /// method. Null before that. It is empty until the game is loaded.
        /// </summary>
        /// <example><code>_checkout = new Checkout(ShelfStock, Wallet);</code></example>
        protected IShelves ShelfStock => _shelves;

        /// <summary>
        /// The spots that the shopkeeper stands in, for the constructor of a system. Read it in <see cref="Assemble"/>,
        /// after the base method. Null before that. No event comes until the game is loaded.
        /// </summary>
        /// <example><code>_checkout = new Checkout(Rings, ShelfStock);</code></example>
        protected IInteractionRings Rings => _rings;

        /// <summary>
        /// The boxes on order and at the door, for the constructor of a system. Read it in <see cref="Assemble"/>, after
        /// the base method. Null before that. It is empty until the game is loaded.
        /// </summary>
        /// <example><code>_panel = new ComputerPanel(Orders, Wallet);</code></example>
        protected IOrdering Orders => _ordering;

        /// <summary>
        /// The boxes in the hands, for the constructor of a system. Read it in <see cref="Assemble"/>, after the base
        /// method. Null before that. It is empty until the game is loaded.
        /// </summary>
        /// <example><code>_guide = new GuideProgress(CarriedBoxes);</code></example>
        protected ICarryStack CarriedBoxes => _carry;

        /// <summary>True when screens and logs for the developer are wanted. A test may override it.</summary>
        /// <example><code>if (IsDevelopmentBuild) _log.Info(details);</code></example>
        protected virtual bool IsDevelopmentBuild => Debug.isDebugBuild;

        /// <inheritdoc/>
        public float RealDelta => _realTime.RealDelta;

        /// <inheritdoc/>
        public double RealTime => _realTime.RealTime;

        /// <inheritdoc/>
        public void Run(Action command) => _guard.Run("Command", command);

#if UNITY_EDITOR
        /// <summary>Editor only. The maps of the Inspector, not checked yet, for the check of the scene.</summary>
        /// <example><code>foreach (ShopMapAsset map in root.MapAssets) Check(map);</code></example>
        public IReadOnlyList<ShopMapAsset> MapAssets => _mapAssets;

        /// <summary>Editor only. The shelves of the Inspector, not checked yet, for the check of the scene.</summary>
        /// <example><code>foreach (ShelfView shelf in root.ShelfViews) Check(shelf);</code></example>
        public IReadOnlyList<ShelfView> ShelfViews => _shelfViews;

        /// <summary>The shelves that the player can buy, for the scene check.</summary>
        /// <example><code>foreach (ShelfView view in root.ExtraShelfViews) Check(view);</code></example>
        public IReadOnlyList<ShelfView> ExtraShelfViews => _extraShelfViews;

        /// <summary>Editor only. The models of the goods, not checked yet, for the check of the scene.</summary>
        /// <example><code>foreach (GoodModel model in root.GoodModels) Check(model);</code></example>
        public IReadOnlyList<GoodModel> GoodModels => _goodModels;

        /// <summary>Editor only. The shopkeeper, not checked yet, for the check of the scene.</summary>
        /// <example><code>bool isUsable = root.ShopkeeperView != null;</code></example>
        public ShopkeeperView ShopkeeperView => _shopkeeperView;

        /// <summary>Editor only. The rings of the Inspector, not checked yet, for the check of the scene.</summary>
        /// <example><code>foreach (RingView ring in root.RingViews) Check(ring);</code></example>
        public IReadOnlyList<RingView> RingViews => _ringViews;

        /// <summary>Editor only. The couriers of the Inspector, or Unity null, for the check of the scene.</summary>
        /// <example><code>bool isUsable = root.CourierView != null;</code></example>
        public CourierView CourierView => _courierView;

        /// <summary>Editor only. The boxes of the Inspector, or Unity null, for the check of the scene.</summary>
        /// <example><code>bool isUsable = root.BoxesView != null;</code></example>
        public BoxesView BoxesView => _boxesView;

        /// <summary>Editor only. The customers of the Inspector, or Unity null, for the check of the scene.</summary>
        /// <example><code>bool isUsable = root.CustomersView != null;</code></example>
        public CustomersView CustomersView => _customersView;

        /// <summary>Editor only. The checkout of the Inspector, or Unity null, for the check of the scene.</summary>
        /// <example><code>bool isUsable = root.CheckoutView != null;</code></example>
        public CheckoutView CheckoutView => _checkoutView;

        /// <summary>
        /// Editor only. What the Inspector holds for buying and placing decor, with the name of each and whether it can be
        /// used, for the check of the scene.
        /// </summary>
        /// <example><code>foreach ((string name, bool isUsable) in root.DecorViews) Check(name, isUsable);</code></example>
        public IReadOnlyList<(string Name, bool IsUsable)> DecorViews => new[]
        {
            ("fallen goods view", _fallenGoodsView != null),
            ("decor view", _decorView != null && _decorView.HasAllParts),
            ("decor grid view", _decorGridView != null && _decorGridView.HasAllParts),
            ("HUD view", _hudView != null && _hudView.HasAllParts),
            ("computer panel view", _panelView != null && _panelView.HasAllParts),
            ("decorate screen view", _decorUiView != null && _decorUiView.HasAllParts),
            ("speech bubble", _speechView != null && _speechView.HasAllParts),
            ("thoughts of the guests", _thoughtView != null && _thoughtView.HasAllParts),
            ("clothes of the regulars", _regularsAsset != null && _customersView != null
                && Array.TrueForAll(_regularsAsset.ReadGuests(), guest => _customersView.HasGuest(guest.Id))),
            ("things of the funny guests", _funnyGuestsAsset != null && _customersView != null
                && Array.TrueForAll(_funnyGuestsAsset.Read(), guest => _customersView.HasThing(guest.Guest.Id))),
            ("guide arrow view", _guideArrowView != null && _guideArrowView.HasAllParts),
            ("photo camera view", _photoCameraView != null && _photoCameraView.HasAllParts),
            ("photo screen view", _photoScreenView != null && _photoScreenView.HasAllParts),
            ("shop lighting", _shopLighting != null && _shopLighting.HasAllParts),
            ("laundry", _laundryView != null && _laundryView.HasAllParts),
            ("alley", _alleyView != null && _alleyView.HasAllParts),
            ("house", _houseView != null && _houseView.HasAllParts),
            ("fly view", _flyView != null && _flyView.HasAllParts),
            ("gift machine view", _giftView != null && _giftView.HasAllParts),
            ("errand view", _errandView != null && _errandView.HasAllParts),
            ("level view", _levelView != null && _levelView.HasAllParts),
            ("book view", _bookView != null && _bookView.HasAllParts),
            ("ledger view", _ledgerView != null && _ledgerView.HasAllParts),
            ("helper view", _helperView != null && _helperView.HasAllParts),
            ("stocker view", _stockerView != null && _stockerView.HasAllParts),
            ("litter view", _litterView != null && _litterView.HasAllParts),
            ("cleaner view", _cleanerView != null && _cleanerView.HasAllParts),
            ("thief view", _thiefView != null && _thiefView.HasAllParts),
            ("call view", _callView != null && _callView.HasAllParts),
            ("festival view", _festivalView != null && _festivalView.HasAllParts),
            ("stars view", _starsView != null && _starsView.HasAllParts),
            ("shop look view", _shopLookView != null && _shopLookView.HasAllParts),
            ("look screen view", _lookScreenView != null && _lookScreenView.HasAllParts),
            ("clothes of the helpers", _stockerView != null && _helperView != null && Array.TrueForAll(
                _tuningAssets, asset => !(asset is HelperTuningAsset people) || _helperView.HasEverybody(people.Read())
                    && people.Read().People.All(
                        person => _stockerView.HasClothes(person.Id) && _cleanerView != null
                            && _cleanerView.HasClothes(person.Id)))),
            ("audio", _audio != null && _audio.HasAllParts),
        };

        /// <summary>Editor only. Cells that the grid can colour at the same time, for the check of the scene.</summary>
        /// <example><code>bool isEnough = root.ColoredCellCount >= decor.Width * decor.Depth;</code></example>
        public int ColoredCellCount => _decorGridView == null ? 0 : _decorGridView.CellCount;

        /// <summary>Editor only. The numbers of the Inspector, not checked yet, for the check of the scene.</summary>
        /// <example><code>foreach (TuningAsset tuning in root.TuningAssets) Check(tuning);</code></example>
        public IReadOnlyList<TuningAsset> TuningAssets => _tuningAssets;

        /// <summary>Editor only. The item list of the Inspector, or Unity null, for the check of the scene.</summary>
        /// <example><code>ItemCatalogAsset items = root.CatalogAsset;</code></example>
        public ItemCatalogAsset CatalogAsset => _catalogAsset;

        /// <summary>
        /// Editor only. Checks and reads every tuning asset again, changed or not. Skipped when not ready or after
        /// a fault. For the menu that loads the assets from disk.
        /// </summary>
        /// <example><code>root.RereadTuning();</code></example>
        public void RereadTuning() => _guard.Run("RereadTuning", () =>
        {
            foreach (TunedValue tunedValue in _tunedValues)
            {
                tunedValue.Reread(_log);
            }
        });
#endif

        // Creation order, ADR-0001. A new system goes at its place here, with the reason for that place.
        //   0 Scene components: ICameraView, IDragInput, IScreenMetrics, IDecorScreen
        //   1 ILog (in Awake, the guard needs it), IRandom (one for rules, one for audio), IWallClock,
        //     ISaveStorage, IJson, SharedTuning, ItemCatalog
        //   2 Wallet, GameClock > SaveService
        //   3 ShopLayout > GridPathfinder, FingerCapture > FloatingStick, DecorSession > Shopkeeper
        //     > Shelves > InteractionRings > CameraRig
        //   4 Ordering > CarryStack > SpeechBubble > Regulars, FunnyGuests > Customers > FallenGoods, Checkout
        //   5 MoneyRecovery > DecorShop > ComputerPanel > DecorateMode > GuideProgress
        //   6 MoneyDisplay, NoticeQueue

        /// <summary>
        /// Checks the scene references, then creates and wires every system. An override must call the base
        /// method first. An error here keeps the game from ever becoming ready.
        /// </summary>
        protected virtual void Assemble()
        {
            CheckSceneReferences();
            _viewsToUnbind = CollectViews();

            // System.Random gives n and -n the same sequence. All seeds are 0 or more and each differs from the others,
            // so they are never such a pair.
            int seed = (int)(_wallClock.UtcNow.Ticks & int.MaxValue);
            _gameRandom = new SeededRandom(seed);
            _audioRandom = new SeededRandom(seed ^ 1);
            _arrivalRandom = new SeededRandom(seed ^ 2);
            _guestRandom = new SeededRandom(seed ^ 4);
            _fallRandom = new SeededRandom(seed ^ 8);
            _alleyRandom = new SeededRandom(seed ^ 16);
            _tipRandom = new SeededRandom(seed ^ 32);
            _giftRandom = new SeededRandom(seed ^ 64);
            _errandRandom = new SeededRandom(seed ^ 128);
            _helperRandom = new SeededRandom(seed ^ 256);
            _oldRandom = new SeededRandom(seed ^ 512);
            _litterRandom = new SeededRandom(seed ^ 1024);
            _thiefRandom = new SeededRandom(seed ^ 2048);
            _eatRandom = new SeededRandom(seed ^ 4096);
            _basketRandom = new SeededRandom(seed ^ 8192);
            _crazeRandom = new SeededRandom(seed ^ 16384);
            _qrRandom = new SeededRandom(seed ^ 32768);
            _looksSeed = seed;

            _json = new JsonUtilityJson();
            _tunedValues = GameData.ReadTuning(_tuningAssets, _log);

            // Before every rule system: they take the catalog in their constructors.
            Catalog = GameData.BuildCatalog(_catalogAsset, _log, IsDevelopmentBuild);

            // After the tuning and the JSON it takes, before every system that earns or spends.
            var wallet = new Wallet(_log, GetTuned<MoneyTuning>(), _json);
            Wallet = wallet;
            _walletLoad = wallet;

            // After the tuning and the JSON it takes, before every system that reads the game time.
            _clock = new GameClock(GetTuned<ClockTuning>(), _json, _log);

            // After the wallet and the clock it listens to, before every system that registers a section.
            _saveService = CreateSaveService(wallet);

            // After the save service, before every system that sells something.
            _unlocks = new Unlocks(Catalog, _json, _log);
            _saveService.Register(_unlocks);

            // After the save service, before the packs that ask for it and the checkout that raises it.
            _level = new ShopLevel(_saveService, GetTuned<LevelTuning>(), _json);
            _saveService.Register(_level);

            // After the catalog and the shared numbers, before every system that walks or stands in the shop.
            CreateLayout();

            // After the layout it walks on, before every system that asks where the shopkeeper is.
            CreateShopkeeper();

            // After the catalog and the clock, before every system that moves goods.
            CreateShelves();

            // After the shopkeeper it looks at, before every system that works in a spot.
            CreateRings();

            // After the shelves and the rings: boxes come from the door and go to a shelf.
            CreateBoxes();

            // After the boxes: the rings, the shelves and the paths they need are there.
            CreateCustomers();

            // After everything that owns goods, before every system that asks if the player could get stuck.
            _stockSources = new IStockSource[] { _shelves, _ordering, _carry, _stocker };
            _moneyRecovery = new MoneyRecovery(Wallet, Catalog, _unlocks, _stockSources, _ordering, _log);
            _offlineSales = new OfflineSales(Catalog, _shelves, Wallet, GetTuned<MoneyTuning>());
            _packShop = new PackShop(Catalog, _unlocks, Wallet, _moneyRecovery, _saveService, _level);
            _tierShop = new TierShop(
                _shopSize, _layout, _unlocks, Wallet, _moneyRecovery, _saveService, this, GetTuned<TierTuning>());
            _tierShop.Covered += SaveAndBuildAgain;

            // Before anything that stands on the map loads: the shelves of the player move with it.
            _layout.Loaded += _tierShop.MoveIn;
            _shelfMovers = new ShelfMovers(_extraShelves, _decorSession, this, GetTuned<TierTuning>());
            _shelfMovers.Covered += SaveAndBuildAgain;

            // On the device, not in the save file. Before everything that moves on the screen.
            _settings = new Settings(new PlayerPrefsStore());

            // After the shopkeeper it follows, before the decorate mode, which moves it.
            CreateCamera();

            // After everything they buy with, order from or place into.
            CreateDecorating();

            // After the wallet, the recovery, the tray and the checkout, before the panel key and the screens.
            CreateGifts();

            // After the recovery, the checkout, the errands and the gift machine, before the guide, which asks who works.
            CreateHelpers();

            // After everything that a step of the guide is about.
            CreateGuide();

            // Last: they only show what the rules did.
            _moneyDisplay = new MoneyDisplay(GetTuned<HudTuning>());
            _notices = new NoticeQueue(GetTuned<HudTuning>());
            new LevelNews(_level, _helpers, _oldPackaging, Catalog, GetTuned<LevelTuning>(), _notices);
            _trophies.Won += win =>
            {
                _moneyDisplay.Add(win.Reward, win.Added, _layout.Anchors.CounterSpot);
                _notices.Show(NoticeId.CupWon);
            };
            _eatIn.Eaten += meal => _moneyDisplay.Add(meal.Money, meal.Added, meal.Place);
            _festivals.Celebrated += day =>
            {
                _moneyDisplay.Add(day.Gift, day.Added, _layout.Anchors.CounterSpot);
                _notices.Show(day.Festival == Festival.Tet ? NoticeId.TetCame : NoticeId.MidAutumnCame);
            };
            _craze.Started += _ => _notices.Show(NoticeId.CrazeBegan);
            _thief.Entered += _ => _notices.ShowNow(NoticeId.ThiefCame);
            _thief.Caught += _ => _notices.ShowNow(NoticeId.ThiefCaught, NoticeId.ThiefCame);
            _thief.Escaped += end =>
            {
                if (end.Units > 0) _notices.ShowNow(NoticeId.ThiefEscaped, NoticeId.ThiefCame);
            };
            CreatePhotos();
        }

        private GameView[] CollectViews()
        {
            var views = new List<GameView>(_views)
            {
                _cameraView, _touchView, _shopkeeperView, _customersView, _courierView, _boxesView, _checkoutView,
                _fallenGoodsView, _decorView, _decorGridView, _hudView, _panelView, _decorUiView,
                _guideArrowView, _flyView, _speechView, _thoughtView, _photoCameraView, _photoScreenView, _shopLighting,
                _laundryView, _alleyView, _houseView, _shopSizeView, _coverView, _settingsView, _giftView,
                _errandView, _levelView, _bookView, _ledgerView, _helperView, _stockerView, _litterView,
                _cleanerView, _thiefView, _callView, _festivalView, _starsView, _shopLookView, _lookScreenView,
                _audio,
            };
            views.AddRange(_shelfViews);
            views.AddRange(_extraShelfViews);
            views.AddRange(_ringViews);
            return views.ToArray();
        }

        /// <summary>
        /// Returns the numbers of type <typeparamref name="T"/> for the constructor of a system. Call it in
        /// <see cref="Assemble"/>, after the base method. Throws when no tuning asset gives that type.
        /// </summary>
        /// <example><code>_shopkeeper = new Shopkeeper(GetTuned&lt;ShopkeeperTuning&gt;());</code></example>
        protected ITuned<T> GetTuned<T>() where T : class
        {
            foreach (TunedValue tunedValue in _tunedValues)
            {
                if (tunedValue is TunedValue<T> match)
                {
                    return match;
                }
            }

            throw new InvalidOperationException($"No tuning asset for {typeof(T).Name}");
        }

        /// <summary>Ticks every rule system once per frame. Skipped when not ready or after a fault.</summary>
        protected virtual void Tick()
        {
            // Tick order, ADR-0001. A new system goes at its place here, with the reason for that place.
            //   1 GameClock: first, so the whole frame uses one time
            //   2 DecorateMode: before Shopkeeper, so its lock works at once
            //   3 Shopkeeper
            //   4 InteractionRings: reads the new shopkeeper position
            //   5 Ordering  6 Shelves
            //   7 ShelfSwap, then CarryStack: the first unit flies in the frame in which the shelf changed
            //      then StockHelper and OrderHelper: the player is always faster than they are
            //   8 Customers: before Checkout, so a customer who just reached the counter is scanned at once
            //      then FallenGoods: it needs to know who took a unit in this frame
            //      then Litter, which needs to know where the guests are, and whoever sweeps it
            //   9 Checkout, then Regulars and FunnyGuests: a line comes up in the frame of its reason, also after paying
            //   10 ComputerPanel
            //   11 GuideProgress: picks its target after every other rule of the frame
            //      then Errands, GiftScreen and ShopBook: they count what the frame did
            //      then PhotoAlbum and PhotoViewer: the small photo waits for the panel
            //      then TierShop and SettingsScreen: everything of the frame is done when they build the shop again
            //   12 SaveService: last, so it captures the finished state
            using (ClockMarker.Auto()) _clock.Tick(_realTime.RawDelta);
            _decorateMode.Tick();
            using (ShopkeeperMarker.Auto()) _shopkeeper.Tick(_realTime.RealDelta);
            _rings.Tick(_realTime.RealDelta);
            _ordering.Tick();
            _shelves.Tick();
            _shelfSwap.Tick();
            _carry.Tick();
            _stocker.Tick();
            _orderer.Tick();
            _streetCall.Tick();
            _craze.Tick();
            _customers.Tick();
            _thoughts.Tick();
            _thief.Tick();
            _fallenGoods.Tick();
            _litter.Tick();
            _cleaner.Tick();
            _checkout.Tick();
            _regulars.Tick();
            _funnyGuests.Tick();
            _panel.Tick();
            _guide.Tick(_realTime.RealDelta);
            _errands.Tick();
            _festivals.Tick();
            _giftScreen.Tick();
            _book.Tick();
            _album.Tick();
            _photoViewer.Tick();
            _tierShop.Tick();
            _shelfMovers.Tick();
            _settingsScreen.Tick();
            _saveService.Tick(_realTime.RealDelta);
        }

        /// <summary>Updates every view once per frame, after Tick. Skipped when not ready or after a fault.</summary>
        protected virtual void UpdateViews()
        {
            // LateUpdate order, ADR-0001.
            //   13 CameraRig > shopkeeper, customers, shipper > rings > shelves, boxes, flying items > lighting
            //      > HUD, computer panel, decorate UI > guide arrow (reads button and tray positions) > audio
            //   14 SaveService.Flush, in RunLateFrame: it captures what every rule and view has finished
            using (CameraMarker.Auto()) _cameraRig.LateTick(_realTime.RealDelta);
            _cameraView.LateTick();
            _shopkeeperView.LateTick();
            _customersView.LateTick();
            _helperView.LateTick();
            _stockerView.LateTick();
            _cleanerView.LateTick();
            _litterView.LateTick();
            _thiefView.LateTick();
            _callView.LateTick();
            _festivalView.LateTick();
            _starsView.LateTick();
            _courierView.LateTick();
            foreach (RingView view in _ringViews) view.LateTick();

            // Before the shelves: a unit that leaves its box now is on its way in the same frame.
            _boxesView.LateTick();
            LateTickShelves();
            _fallenGoodsView.LateTick();
            _checkoutView.LateTick();
            _decorView.LateTick();
            _decorGridView.LateTick();

            // The panel and the decorate screen let pictures fly to the button, so the button comes first and the
            // pictures come last.
            _speechView.LateTick();
            _thoughtView.LateTick();
            _hudView.LateTick();
            _errandView.LateTick();
            _levelView.LateTick();
            _panelView.LateTick();
            _photoScreenView.LateTick();
            _settingsView.LateTick();
            _giftView.LateTick();
            _bookView.LateTick();
            _ledgerView.LateTick();
            _decorUiView.LateTick();
            _lookScreenView.LateTick();
            _guideArrowView.LateTick();
            _flyView.LateTick();
            _touchView.LateTick();
            _coverView.LateTick();

            _laundryView.LateTick();
            _alleyTraffic.Tick();
            _alleyView.LateTick();
            _houseView.LateTick();
            _shopLighting.LateTick();

            // After every view of the shop, so the photo shows this frame.
            _photoCameraView.LateTick();

            // Last, so it hears what every view of this frame did.
            _audio.LateTick(_realTime.RealDelta);
        }

        private void Awake()
        {
            Application.targetFrameRate = TargetFps;

            _wallClock = new SystemWallClock();
            _reloadsAfterFault = !Application.isEditor;
            _buildAgain = ReloadScene;
            _log = new UnityLog();
            _guard = new EntryGuard(_log);
            _runFrame = RunFrame;
            _runLateFrame = RunLateFrame;
            _enterBackground = EnterBackground;
            _leaveBackground = LeaveBackground;

#if UNITY_EDITOR
            EditorApplication.pauseStateChanged += RereadAfterPause;
#endif

            _guard.Assemble("Awake", () =>
            {
                Assemble();

                // Here and not in Assemble: the systems that an override adds must be loaded too.
                LoadGame();
                CreateDevelopmentScreens();
            });
        }

        // The only place that acts on a fault. One that came in the background waits here for the return.
        private void Update()
        {
            _guard.Run("Update", _runFrame);

            if (_guard.IsFaulted && !_isFaultHandled)
            {
                _isFaultHandled = true;
                var limiter = new ReloadLimiter(new PlayerPrefsReloadTimes(), _wallClock);
                new FaultRecovery(_storage, limiter, ReloadScene, ShowFault)
                    .Begin(_reloadsAfterFault && _guard.IsReady);
            }
        }

        private void LateUpdate() => _guard.Run("LateUpdate", _runLateFrame);

        private void OnApplicationPause(bool isPaused) =>
            _guard.Run("OnApplicationPause", isPaused ? _enterBackground : _leaveBackground);

        // Android may close the app with or without a pause before it. A second call does nothing.
        private void OnApplicationQuit() => _guard.Run("OnApplicationQuit", _enterBackground);

        private void OnDestroy()
        {
            _backKey?.Dispose();
            _photoPictures?.Dispose();

            // The next GameRoot reads the same files.
            _storage?.WaitUntilIdle(Logic.Foundation.SaveService.MaxWaitMilliseconds);
            _photoStorage?.WaitUntilIdle(Logic.Foundation.SaveService.MaxWaitMilliseconds);

#if UNITY_EDITOR
            EditorApplication.pauseStateChanged -= RereadAfterPause;
#endif

            // A view that was never active gets no OnDestroy. Unity may also have destroyed it before this
            // object, so there is no == null check here: its subscriptions still have to go.
            foreach (GameView view in _viewsToUnbind)
            {
                view.Unbind();
            }
        }

#if UNITY_EDITOR
        // Numbers edited and saved during a pause have the same dirty count as before, so Update misses them.
        private void RereadAfterPause(PauseState state)
        {
            if (state == PauseState.Unpaused)
            {
                RereadTuning();
            }
        }
#endif

        // The time comes before Tick, so every system ticks with the time of its own frame.
        private void RunFrame()
        {
#if UNITY_EDITOR
            // First, so the whole frame uses one set of numbers.
            foreach (TunedValue tunedValue in _tunedValues)
            {
                tunedValue.RereadIfChanged(_log);
            }
#endif

            _realTime.Advance(Time.unscaledDeltaTime);
            CheckTimeScale();
            Tick();
        }

        // The save comes last, so it holds the finished frame.
        private void RunLateFrame()
        {
            UpdateViews();
            _saveService.Flush();
        }

        // Load order, ADR-0004, section 4. The safety net comes after Load, once every unit has its owner. The views are bound before FinishLoading, so they hear that the game is loaded.
        private void LoadGame()
        {
            _saveService.Load();
            OwnedPacks.Open(_unlocks, Catalog, _shelves, _stockSources, _layout, _walletLoad.PaidPacks);

            // A shop from before the levels keeps every pack, so it has the level for them.
            foreach (PackDef pack in Catalog.Packs)
            {
                if (_unlocks.IsOpen(pack.Id)) _level.RaiseTo(pack.Level);
            }

            _moneyRecovery.ApplySafetyNet();
            if (_saveService.HasLoadedFile)
            {
                _offlineSales.TakeGoods(
                    _saveService.LastSaveUtc, _wallClock.UtcNow, _helpers.WorkingCount,
                    _helpers.At(HelperRole.Shelves) != null && _helpers.At(HelperRole.Orders) != null);
                _clock.ApplyAbsence(_saveService.LastSaveUtc, _wallClock.UtcNow);
            }

            // The place is not in the save file: every start is behind the counter.
            _shopkeeper.PlaceAt(_layout.Anchors.CounterSpot, _layout.Anchors.CounterFacingDegrees);
            BindViews();

            _saveService.FinishLoading();
            _helpers.WelcomeThePresent();
            _oldPackaging.OpenBoxes();
            if (_tierShop.HasMovedIn) GreetInTheBigShop();
            if (_offlineSales.UnitsSold > 0) PayForTheAbsence();
            _clock.AnnounceLoaded();

            // Last: before this there is nothing to go back from.
            _backKey = new BackKey(
                _settingsScreen, _photoViewer, _giftScreen, _book, _ledgerScreen, _decorateMode, _panel, this);
        }

        // The HUD is there by now, so the money flies in as one +N.
        private void PayForTheAbsence()
        {
            int added = _offlineSales.Pay();
            _moneyDisplay.Add(_offlineSales.Income, added, _layout.Anchors.CounterSpot);
            _notices.Show(NoticeId.SoldWhileAway);
            _saveService.RequestSave(SaveReason.MoneySpent);
        }

        private void GreetInTheBigShop()
        {
            _notices.Show(_tierShop.StowedCount > 0 ? NoticeId.ShopGrewStowed : NoticeId.ShopGrew);
            _saveService.RequestSave(SaveReason.MoneySpent);
        }

        // The wallet knows that the bigger shop is paid, and the next start moves in: ShopSize, TierShop.MoveIn.
        private void SaveAndBuildAgain()
        {
            _saveService.SaveNowBlocking();
            _buildAgain();
        }

        // The next start finds no save file, so it is a new shop. The settings and the photos are not in the save file.
        private void StartOver()
        {
            if (_saveService.TryGiveUp()) _buildAgain();
            else _settingsScreen.StayHere();
        }

        private void BindViews()
        {
            // First: the shelves of the big shop must be there before they are bound.
            _shopSizeView.Bind(_shopSize.IsBig);
            _shownShelves = FindShownShelves();
            _coverView.Bind(_tierShop, _settingsScreen, _shelfMovers);
            _screenMetrics.Follow(_settings, GetTuned<HudTuning>().Value.BigUiFactor);
            _settingsView.Bind(_settings, _settingsScreen, _screenMetrics, this, this);
            ITuned<ShopkeeperTuning> tuning = GetTuned<ShopkeeperTuning>();
            _cameraView.Bind(_cameraRig);
            _shopkeeperView.Bind(
                _shopkeeper, _carry, tuning, this, _shelfSwap, _shelves, _cameraRig, _screenMetrics);
            for (int i = 0; i < _shelves.All.Count; i++)
            {
                _shownShelves[i].Bind(
                    _shelves, _shelves.All[i], _shelfSwap, _itemVisuals, _goodModels, _clock, _cameraRig, _screenMetrics,
                    GetTuned<ShelfTuning>().Value.SlotsPerRow, _shelfKinds, _trophies, _craze);
            }

            foreach (RingView view in _ringViews) view.Bind(_rings, this);
            _courierView.Bind(_ordering, _clock, GetTuned<OrderingTuning>());
            _boxesView.Bind(
                _ordering, _carry, Catalog, _itemVisuals, _clock, _shopkeeperView, _courierView, _shownShelves, _boxSpots,
                GetTuned<CarryTuning>(), GetTuned<OrderingTuning>(), GetTuned<SharedTuning>());
            _customersView.Bind(
                _customers, _funnyGuests, _goodModels, _clock, _cameraRig, GetTuned<CustomerTuning>());
            _speechView.Bind(_speech, _customers, _decorSession, _clock, _cameraView, _screenMetrics);
            _thoughtView.Bind(
                _thoughts, _speech, _itemVisuals, GetTuned<BasketTuning>().Value.StackDecor, _clock, _screenMetrics);
            _fallenGoodsView.Bind(_fallenGoods, _shownShelves, _goodModels, _clock);
            _checkoutView.Bind(_checkout, _customersView, _goodModels, _clock);
            _touchView.Bind(_finger, _stick, _decorSession, _saveService, _screenMetrics, tuning, this,
                new IOverlayScreen[] { _photoViewer, _settingsScreen, _giftScreen, _book, _ledgerScreen });
            BindDecorViews();
            BindPhotoViews();
            BindGiftViews();
            BindHelperViews();
            BindLighting();

            // Last, after every unit has its place, or loading would make a lot of noise.
            BindAudio();
        }

        // The shelves of the player stand where their pieces stand, and what they sell from is a spot like any other.
        private ShelfView[] FindShownShelves()
        {
            var shown = new List<ShelfView>(_shelves.All.Count);
            _fixedShelfCount = Math.Min(_shelfViews.Length, _shopSize.ShelfCount);
            for (int i = 0; i < _fixedShelfCount; i++) shown.Add(_shelfViews[i]);

            for (int i = 0; i < _extraShelfViews.Length; i++)
            {
                ShelfView view = _extraShelfViews[i];
                bool isThere = _extraShelves.TryGetCenter(i, out System.Numerics.Vector2 center);
                view.gameObject.SetActive(isThere);
                System.Numerics.Vector2 spot = center - new System.Numerics.Vector2(0f, ExtraShelves.SpotDistance);
                _rings.Place(view.Marker.Id, isThere ? spot : null);
                if (!isThere) continue;

                view.transform.position = FloorSpace.ToUnity(spot, view.transform.position.y);
                shown.Add(view);
            }

            return shown.ToArray();
        }

        private void LateTickShelves()
        {
            // While the player places them they are decor, without goods.
            bool isDecor = _decorView.ShowsShelves;
            for (int i = _fixedShelfCount; i < _shownShelves.Length; i++)
            {
                GameObject shelf = _shownShelves[i].gameObject;
                if (shelf.activeSelf == isDecor) shelf.SetActive(!isDecor);
            }

            for (int i = 0; i < _shownShelves.Length; i++) _shownShelves[i].LateTick();
        }

        private void BindDecorViews()
        {
            ITuned<DecorateTuning> tuning = GetTuned<DecorateTuning>();
            ITuned<PanelTuning> panelTuning = GetTuned<PanelTuning>();
            _decorView.Bind(_layout, _decorateMode, Catalog, _itemVisuals, _cameraView, this, tuning, _extraShelves);
            _decorGridView.Bind(_layout, _decorateMode, Catalog, this, tuning);
            _flyView.Bind();
            _hudView.Bind(
                Wallet, _checkout, _saveService, _cameraView, _moneyDisplay, _notices, _layout, _decorateMode, _panel,
                _screenMetrics, this, GetTuned<HudTuning>(), tuning, panelTuning, this);
            _hudView.PictureNotices(id =>
                id == NoticeId.CrazeBegan && _itemVisuals.TryGetGood(_craze.LastGoodId, out ItemVisuals.GoodVisual wanted)
                    ? wanted.Icon : null);
            _panelView.Bind(
                _panel, _itemVisuals, _screenMetrics, this, panelTuning, GetTuned<SharedTuning>(), this, _settingsScreen,
                _settings, _hudView, _flyView, _guide, GetTuned<GuideTuning>(), _photoViewer, _photoPictures);
            _decorUiView.Bind(
                _layout, _decorateMode, _decorScreenLayout, Catalog, _itemVisuals, _dragInput, _screenMetrics, this,
                tuning, this, _decorView, _hudView, _flyView);
            _guideArrowView.Bind(
                _guide, _cameraView, _cameraRig, _screenMetrics, this, GetTuned<GuideTuning>(), _shownShelves, _boxSpots,
                _hudView, _decorUiView, _settings);
        }

        private void BindPhotoViews()
        {
            _photoCameraView.Bind(
                _photoMoment, _album, _layout, GetTuned<CameraTuning>(), GetTuned<PhotoTuning>(), _log);
            _photoScreenView.Bind(_photoViewer, _photoPictures, _screenMetrics, this, this);
        }

        private void BindGiftViews()
        {
            ITuned<GiftTuning> tuning = GetTuned<GiftTuning>();
            _giftView.Bind(_giftScreen, _gifts, Catalog, _itemVisuals, this, _settings, tuning, this);
            _errandView.Bind(_errands, _gifts, _itemVisuals, this, _decorSession, tuning);
        }

        private void BindHelperViews()
        {
            _levelView.Bind(_level, _book, _decorSession, _saveService, this, this);
            _ledgerView.Bind(_ledgerScreen, _ledger, this, _settings, this);
            _bookView.Bind(
                _book, _helpers, _oldPackaging, Catalog, _goodModels, this, _settings, GetTuned<LevelTuning>(), this);
            _helperView.Bind(_helpers, _checkout, _clock);
            _stockerView.Bind(
                _stocker, _helpers, _helperView.Habits, _shownShelves, Catalog, _itemVisuals, _clock,
                GetTuned<CarryTuning>(), GetTuned<SharedTuning>());
            _orderer.Ordered += _helperView.SmileAtOrder;
            _litterView.Bind(_litter, _clock);
            _cleanerView.Bind(_cleaner, _helpers, _helperView.Habits, _clock);
            _thiefView.Bind(_thief, _clock);
            _callView.Bind(_streetCall, _clock, _cameraRig);
            _festivalView.Bind(_festivals);
            _starsView.Bind(
                _stars, _customers, GetTuned<StarTuning>(), _cameraRig, _decorSession, _saveService, _clock, this);
            _shopLookView.Bind(_look);
            _lookScreenView.Bind(
                _look, GetTuned<LookTuning>(), _decorateMode, _decorScreenLayout, _screenMetrics, Wallet, this, this);
            ShowPackaging();
            _oldPackaging.Changed += ShowPackaging;
        }

        private void ShowPackaging()
        {
            foreach (GoodModel model in _goodModels) model.SetOld(_oldPackaging.IsOn(model.Good.ToSource().Id));
        }

        private void BindLighting()
        {
            ITuned<LightingTuning> tuning = GetTuned<LightingTuning>();
            _shopLighting.Bind(new DayLight(_clock, _decorSession, this, tuning, GetTuned<SharedTuning>()), tuning);
            _laundryView.Bind(_clock);
            _alleyTraffic = new AlleyTraffic(
                _clock, _alleyRandom, GetTuned<AlleyTuning>(), GetTuned<CustomerTuning>(), _alleyView.RoadLength);
            _alleyView.Bind(_alleyTraffic, _clock, _settings);
            _houseView.Bind(_layout, _shopkeeper, _decorateMode, this);
        }

        private void BindAudio() => _audio.Bind(new AudibleGame
        {
            Shopkeeper = _shopkeeper,
            Rings = _rings,
            Ordering = _ordering,
            Carry = _carry,
            Shelves = _shelves,
            Unlocks = _unlocks,
            Tiers = _tierShop,
            Clock = _clock,
            Customers = _customers,
            Fallen = _fallenGoods,
            Litter = _litter,
            Thief = _thief,
            EatIn = _eatIn,
            Baskets = _baskets,
            QrPay = _qrPay,
            Thoughts = _thoughts,
            Call = _streetCall,
            Festivals = _festivals,
            Tricks = _funnyGuests,
            Checkout = _checkout,
            Wallet = Wallet,
            Panel = _panel,
            Photos = _photoViewer,
            Gifts = _giftScreen,
            Errands = _errands,
            Level = _level,
            Trophies = _trophies,
            Book = _book,
            Ledger = _ledgerScreen,
            DecorShop = _decorShop,
            DecorSession = _decorSession,
            DecorateMode = _decorateMode,
            Hud = _hudView,
            Money = _moneyDisplay,
            Notices = _notices,
            Guide = _guide,
            Camera = _cameraView,
            Screen = _screenMetrics,
            Settings = _settings,
            SettingsScreen = _settingsScreen,
            Random = _audioRandom,
            MaterialOf = id => id != null && _itemVisuals.TryGetGood(id, out ItemVisuals.GoodVisual good)
                ? good.SoundMaterial
                : SoundMaterial.None,
            BoxSpots = _boxSpots,
            Tuning = GetTuned<AudioTuning>(),
            Shared = GetTuned<SharedTuning>(),
            CheckoutTuning = GetTuned<CheckoutTuning>(),
            CustomerTuning = GetTuned<CustomerTuning>(),
        });

        // After loading: every step that can throw has passed, so an error leaves no screen behind.
        private void CreateDevelopmentScreens()
        {
            SelfCheckView.Create(transform, IsDevelopmentBuild, new SelfCheck(_json), _screenMetrics);
            if (_saveTest != null)
            {
                SaveTestView.Create(
                    transform, _saveTest, Wallet, _clock, _saveService, _ordering, Catalog, this, _screenMetrics);
            }
        }

        private void ReloadScene() => SceneManager.LoadScene(gameObject.scene.name);

        // The fault may be that the scene has no such view.
        private void ShowFault(Action onTapped)
        {
            if (_faultView != null)
            {
                _faultView.Show(onTapped);
            }
        }

        // One error per deviation, which lasts until the scale is 1 again. Logged, not thrown: an exception
        // here would stop the game.
        private void CheckTimeScale()
        {
            if (!IsDevelopmentBuild)
            {
                return;
            }

            bool isOff = Time.timeScale != 1f;
            if (isOff && !_isTimeScaleOff)
            {
                _log.Error($"timeScale is {Time.timeScale}, it must stay 1 (ADR-0002)");
            }

            _isTimeScaleOff = isOff;
        }

        // Android may report the same change twice, so each way runs only when the other one came before it.
        private void EnterBackground()
        {
            if (_clock.HasPause(PauseReason.Background))
            {
                // The save on the way out had to wait for a slow write. This is its last chance.
                if (_saveService.HasPendingSave)
                {
                    _saveService.SaveNowBlocking();
                }

                return;
            }

            // First: the save below may take a second, and nothing may sound during it.
            _audio.Suspend();
            _shopkeeper.Halt();
            _decorateMode.CancelDrag();
            if (!_settingsScreen.IsOpen) _panel.Close();
            _giftScreen.Close();
            _book.Close();
            _ledgerScreen.Close();
            _backgroundSince = _wallClock.UtcNow;
            _saveService.SaveNowBlocking();
            _clock.AddPause(PauseReason.Background);
        }

        // Unity also reports a return right after Awake, with no way out before it.
        private void LeaveBackground()
        {
            if (!_clock.HasPause(PauseReason.Background))
            {
                return;
            }

            // Before the pause ends, or the clock would run on at the old time of day.
            _clock.ApplyAbsence(_backgroundSince, _wallClock.UtcNow);
            _clock.RemovePause(PauseReason.Background);
            _audio.Resume();
        }

        private void CreateLayout()
        {
            ITuned<SharedTuning> tuning = GetTuned<SharedTuning>();
            _layout = new ShopLayout(GameData.BuildMaps(_mapAssets, _log), Catalog, tuning, _json, _log);
            _saveService.Register(_layout);
            _pathfinder = new GridPathfinder(_layout, tuning, _log);
        }

        private void CreateShopkeeper()
        {
            ITuned<ShopkeeperTuning> tuning = GetTuned<ShopkeeperTuning>();
            _finger = new FingerCapture();
            _stick = new FloatingStick(_finger, _screenMetrics, tuning);
            _decorSession = new DecorSession();
            _shopkeeper = new Shopkeeper(
                _layout, AddKeyboard(_stick), _cameraView, _decorSession, tuning, _log);
        }

        private void CreateShelves()
        {
            _itemVisuals = new ItemVisuals(_catalogAsset, Catalog);
            var defs = new List<ShelfDef>();
            foreach (ShelfView view in _shelfViews) defs.Add(view.ReadDef());
            foreach (ShelfView view in _extraShelfViews) defs.Add(view.ReadDef());

            _extraShelves = new ExtraShelves(_layout, Catalog, _extraShelfViews.Length);
            _shopSize = new ShopSize(
                _walletLoad, _layout, _unlocks, Array.FindAll(_shelfViews, view => !view.Marker.IsInBigShopOnly).Length,
                _shelfViews.Length, GetTuned<TierTuning>(), _extraShelves);
            _shelves = new Shelves(
                defs, Catalog, _clock, _saveService, GetTuned<ShelfTuning>(), GetTuned<SharedTuning>(), _json, _log,
                _shopSize, _extraShelves);
            _saveService.Register(_shelves);
        }

        // The area of a shelf is a spot too, but nothing is drawn for it. The save file is not read yet, so the shelves of
        // the big shop are in the list as well: in the small shop they are behind the wall.
        private void CreateRings()
        {
            var spots = new List<SpotDef>();
            foreach (RingView view in _ringViews) spots.Add(view.Marker.ReadSpot());
            foreach (ShelfView view in _shelfViews) spots.Add(view.Marker.ReadSpot());
            foreach (ShelfView view in _extraShelfViews) spots.Add(view.Marker.ReadSpot());

            _rings = new InteractionRings(
                spots, _shopkeeper, _clock, _saveService, GetTuned<InteractionTuning>(), _log);
        }

        private void CreateBoxes()
        {
            _shelfKinds = new ShelfKinds(Catalog, _unlocks, GetTuned<ShelfTuning>());
            _ordering = new Ordering(
                Catalog, Wallet, _clock, _saveService, _unlocks, GetTuned<OrderingTuning>(), _json, _log, _shelfKinds);
            _saveService.Register(_ordering);

            SpotMarker door = null;
            foreach (RingView view in _ringViews)
            {
                if (view.Marker.Kind == SpotKind.Delivery) door = view.Marker;
            }

            _boxSpots = door == null ? Array.Empty<System.Numerics.Vector2>() : door.ReadBoxSpots();
            var shelfBySpot = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (ShelfView view in _shelfViews) shelfBySpot.Add(view.Marker.Id, view.Marker.ShelfId);
            foreach (ShelfView view in _extraShelfViews) shelfBySpot.Add(view.Marker.Id, view.Marker.ShelfId);

            var places = new CarryPlaces(door == null ? null : door.Id, _boxSpots, shelfBySpot);
            _carry = new CarryStack(
                _ordering, _ordering, _shelves, _rings, _shopkeeper, _clock, _saveService, Catalog, places,
                GetTuned<CarryTuning>(), _json, _log);
            _saveService.Register(_carry);
            _stocker = new StockHelper(
                _ordering, _ordering, _carry, _shelves, _pathfinder, _decorSession, _clock, _saveService, Catalog,
                _boxSpots, _stockerView.ReadHome(), GetTuned<HelperTuning>(), GetTuned<CarryTuning>(), _json, _log);
            _saveService.Register(_stocker);
            _shelfSwap = new ShelfSwap(
                _shelves, _carry, _rings, _shopkeeper, _clock, _saveService, Catalog, _unlocks, places,
                GetTuned<UnlockTuning>());
        }

        private void CreateCustomers()
        {
            _speech = new SpeechBubble(_clock);
            _regulars = new Regulars(
                _regularsAsset.ReadGuests(), new SpeechLines(_regularsAsset.ReadTopics()), _speech, _layout, Catalog,
                _guestRandom, GetTuned<RegularTuning>(), GetTuned<CustomerTuning>(), _json, _log);
            _saveService.Register(_regulars);
            _funnyGuests = new FunnyGuests(
                _funnyGuestsAsset.Read(), _speech, _layout, _clock, _guestRandom, GetTuned<FunnyTuning>(),
                GetTuned<RegularTuning>(), _json, _log);
            _saveService.Register(_funnyGuests);
            _customers = new Customers(
                _shelves, _layout, _layout, _pathfinder, _decorSession, Catalog, _clock, _saveService, _gameRandom,
                _arrivalRandom, _looksSeed, new SpecialGuests(_funnyGuests, _regulars), GetTuned<CustomerTuning>(), _log,
                _shopSize, _shelfKinds);
            _fallenGoods = new FallenGoods(
                _shelves, _customers, _layout, _shopkeeper, _clock, _fallRandom,
                Array.ConvertAll(_funnyGuestsAsset.Read(), guest => guest.Guest.Id), GetTuned<FallTuning>(),
                GetTuned<ShelfTuning>(), GetTuned<SharedTuning>());

            foreach (RingView view in _ringViews)
            {
                if (view.Marker.Kind == SpotKind.Counter) _counterSpotId = view.Marker.Id;
            }

            _charm = new ShopCharm(_layout, Catalog, _tipRandom, GetTuned<CheckoutTuning>());
            _checkout = new Checkout(
                _customers, _shelves, _rings, _counterSpotId, Catalog, Wallet, _clock, _saveService,
                GetTuned<CheckoutTuning>(), _log, _charm, _shelfKinds);
        }

        private void CreateCamera() => _cameraRig = new CameraRig(
            _shopkeeper, _layout, _decorSession, _screenMetrics, this, GetTuned<CameraTuning>(),
            GetTuned<SharedTuning>(), _settings);

        private void CreateDecorating()
        {
            ITuned<SharedTuning> shared = GetTuned<SharedTuning>();
            ITuned<DecorateTuning> tuning = GetTuned<DecorateTuning>();
            _decorShop = new DecorShop(
                Catalog, _unlocks, Wallet, _moneyRecovery, _layout, _layout, shared, _saveService, _log,
                _shopSize);
            _panel = new ComputerPanel(
                _rings, _unlocks, _ordering, _shelves, _decorShop, _packShop, _tierShop, Wallet, _layout, _decorSession,
                this, GetTuned<PanelTuning>(), _log, _settings);
            _settingsScreen = new SettingsScreen(_panel, _clock, this, GetTuned<TierTuning>());
            _settingsScreen.Covered += StartOver;
            _decorScreenLayout = new DecorScreenLayout(_screenMetrics, tuning, shared);
            _dragInput = new DecorDragInput(_finger, _decorScreenLayout, _layout);
            _decorateMode = new DecorateMode(
                _dragInput, _decorScreenLayout, _decorView, _screenMetrics, _cameraView, _cameraRig, _layout, _layout,
                _decorSession, _clock, _panel, Catalog, _saveService, this, tuning, shared,
                new DecorResale(_layout, _layout, Wallet, GetTuned<MoneyTuning>()), _log);
            _dragInput.ReadScrollFrom(() => _decorateMode.TrayScroll);
        }

        private void CreateGifts()
        {
            ITuned<GiftTuning> tuning = GetTuned<GiftTuning>();
            _gifts = new GiftMachine(
                Catalog, Wallet, _moneyRecovery, _layout, _layout, _saveService, _giftRandom, tuning,
                GetTuned<SharedTuning>(), _json, _log);
            _saveService.Register(_gifts);
            _giftScreen = new GiftScreen(_gifts, _rings, _decorSession, this, tuning, _settings);
            _errands = new Errands(
                _shelves, _checkout, _carry, _gifts, _clock, _saveService, _errandRandom, tuning, _json);
            _saveService.Register(_errands);
        }

        private void CreateHelpers()
        {
            ITuned<HelperTuning> tuning = GetTuned<HelperTuning>();
            _helpers = new Helpers(Wallet, _moneyRecovery, _saveService, _level, _helperRandom, tuning, _json);
            _saveService.Register(_helpers);
            _checkout.LetHelp(_helpers);
            _stocker.LetHelp(_helpers);
            _orderer = new OrderHelper(
                _helpers, _ordering, _shelves, new IStockSource[] { _ordering, _carry, _stocker }, _clock, _saveService,
                tuning);
            _litter = new Litter(
                _checkout, _customers, _layout, Catalog, _decorSession, _shopkeeper, _level, _clock, _litterRandom,
                GetTuned<LitterTuning>());
            _charm.LookAtTheFloor(_litter);
            _cleaner = new CleanHelper(
                _helpers, _litter, _pathfinder, _decorSession, _clock, _saveService, _cleanerView.ReadHome(), tuning,
                GetTuned<LitterTuning>());
            _thief = new Thief(
                _shelves, _fallenGoods, _layout, _pathfinder, _decorSession, _shopkeeper, _level, Wallet, _clock,
                _saveService, _thiefRandom, GetTuned<ThiefTuning>());
            _stars = new ShopStars(
                _customers, () => _litter.Count, _charm.Count, _clock, GetTuned<StarTuning>(), _json);
            _saveService.Register(_stars);
            _customers.ComeFor(_stars);
            _eatIn = new EatIn(_layout, Catalog, _pathfinder, Wallet, _eatRandom, GetTuned<EatTuning>());
            _customers.LetEat(_eatIn);
            _baskets = new Baskets(_layout, Catalog, _pathfinder, _basketRandom, GetTuned<BasketTuning>());
            _customers.LetCarry(_baskets);
            _qrPay = new QrPay(_layout, Catalog, _pathfinder, _checkout, _qrRandom, GetTuned<QrPayTuning>());
            _customers.LetPayAlone(_qrPay);
            _craze = new Craze(
                _shelves, Catalog, _clock, _saveService, _crazeRandom, () => _level.Level, GetTuned<CrazeTuning>());
            _customers.Crave(_craze);
            _thoughtView.See(_cameraView);
            _thoughts = new GuestThoughts(
                _customers, _finger, _thoughtView, _screenMetrics, _decorSession, _clock, _realTime,
                GetTuned<ThoughtTuning>());
            _streetCall = new StreetCall(
                _layout, Catalog, _shopkeeper, _clock, _saveService, GetTuned<CallTuning>());
            _customers.Hear(_streetCall);
            _festivals = new Festivals(FindCalendar(), Wallet, _saveService, GetTuned<FestivalTuning>(), _json);
            _saveService.Register(_festivals);
            _shelfKinds.Celebrate(_festivals);
            _regulars.Celebrate(_festivals);
            _look = new ShopLook(Wallet, _moneyRecovery, _saveService, GetTuned<LookTuning>(), _json);
            _saveService.Register(_look);
            _trophies = new Trophies(Wallet, _saveService, GetTuned<TrophyTuning>(), _json);
            _saveService.Register(_trophies);
            _checkout.ItemScanned += _level.AddUnit;
            _checkout.ItemScanned += _helpers.AddScan;
            _checkout.ItemScanned += _trophies.AddUnit;
            _errands.Finished += _level.AddErrand;
            _level.TicketEarned += () => _gifts.GiveThanks();

            // In the order of the catalog, so the book always looks the same.
            var oldGoods = new List<string>();
            foreach (GoodDef good in Catalog.GoodsOnSale)
            {
                GoodModel model = GoodModel.Find(_goodModels, good.Id);
                if (model != null && model.HasOldPackaging) oldGoods.Add(good.Id);
            }

            _oldPackaging = new OldPackaging(
                oldGoods, _level, _unlocks, _saveService, _oldRandom, GetTuned<LevelTuning>(), _json);
            _saveService.Register(_oldPackaging);
            _book = new ShopBook(_helpers, _oldPackaging, _decorSession, this, tuning, _settings);
            _ledger = new MoneyLedger(Wallet, _clock, _json);
            _saveService.Register(_ledger);
            _ledgerScreen = new LedgerScreen(_decorSession);
        }

        private void CreateGuide()
        {
            ITuned<GuideTuning> tuning = GetTuned<GuideTuning>();
            var work = new GuideWork(
                _ordering, _carry, _shelves, _shelfSwap, _customers, _rings, _shopkeeper, Catalog, _decorShop, _layout,
                _clock, _boxSpots, _counterSpotId, tuning, _helpers);
            _guide = new GuideProgress(
                work, _carry, _ordering, _checkout, _decorShop, _panel, _decorSession, _decorateMode, _shopkeeper,
                _clock, _saveService, this, tuning, _json);
            _saveService.Register(_guide);
        }

        // The files are the record, so there is nothing to register with the save service.
        private void CreatePhotos()
        {
            ITuned<PhotoTuning> tuning = GetTuned<PhotoTuning>();
            _photoStorage = new PhotoFileStorage(FindPhotoFolder(), _log);
            _album = new PhotoAlbum(_photoStorage, _wallClock, tuning, _log);
            _photoMoment = new PhotoMoment(_clock, _speech, Catalog, _regularsAsset.NameOf);
            _photoViewer = new PhotoViewer(
                _album, _panel, _decorSession, new AndroidPhotoShare(_log), this, tuning);
            _photoPictures = new PhotoPictures(_album, _photoViewer);
        }

        private IStickInput AddKeyboard(FloatingStick stick)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (IsDevelopmentBuild) return new KeyboardStick(stick);
#endif
            return stick;
        }

        private SaveService CreateSaveService(Wallet wallet)
        {
            _storage = new SaveFileStorage(FindSaveFolder(), new FileOps(), _wallClock, _log);
            var format = new SaveFormat(_json, Application.version, Array.Empty<ISaveUpgrade>());
            var saveService = new SaveService(
                _storage, format, _wallClock, GetTuned<SaveTuning>(), _clock, wallet, wallet, _log,
                IsDevelopmentBuild);
            saveService.Register(wallet);
            saveService.Register(_clock);
            if (IsDevelopmentBuild)
            {
                _saveTest = new SaveTestSection(wallet, _json);
                saveService.Register(_saveTest);
            }

            return saveService;
        }

        private static string FindSaveFolder()
        {
#if UNITY_EDITOR
            string testFolder = SessionState.GetString(SaveFolderKey, "");
            if (testFolder.Length > 0)
            {
                return testFolder;
            }
#endif
            return Path.Combine(Application.persistentDataPath, "save");
        }

        // The festivals follow the real date. A test says which day it is, or it would fail on the days of Tết.
        private IWallClock FindCalendar()
        {
#if UNITY_EDITOR
            string testDay = SessionState.GetString(CalendarDayKey, "");
            if (testDay.Length > 0) return new CalendarOfATest(testDay);
#endif
            return _wallClock;
        }

        // Next to the save files. A test keeps its photos in its own folder.
        private static string FindPhotoFolder()
        {
#if UNITY_EDITOR
            string testFolder = SessionState.GetString(SaveFolderKey, "");
            if (testFolder.Length > 0) return Path.Combine(testFolder, "photos");
#endif
            return Path.Combine(Application.persistentDataPath, "photos");
        }

        // Unity's == null also catches an empty Inspector slot and a destroyed object. ?? does not.
        private void CheckSceneReferences()
        {
            var missing = new List<string>();

            AddIfEmpty(_cameraView, nameof(_cameraView), missing);
            AddEmptySlots(_views, nameof(_views), missing);
            AddEmptySlots(_tuningAssets, nameof(_tuningAssets), missing);
            AddIfEmpty(_catalogAsset, nameof(_catalogAsset), missing);
            AddEmptySlots(_mapAssets, nameof(_mapAssets), missing);
            AddIfEmpty(_faultView, nameof(_faultView), missing);
            AddIfEmpty(_screenMetrics, nameof(_screenMetrics), missing);
            AddIfEmpty(_touchView, nameof(_touchView), missing);
            AddIfEmpty(_shopkeeperView, nameof(_shopkeeperView), missing);
            AddEmptySlots(_shelfViews, nameof(_shelfViews), missing);
            AddEmptySlots(_extraShelfViews, nameof(_extraShelfViews), missing);
            AddEmptySlots(_goodModels, nameof(_goodModels), missing);
            AddEmptySlots(_ringViews, nameof(_ringViews), missing);
            AddIfEmpty(_courierView, nameof(_courierView), missing);
            AddIfEmpty(_boxesView, nameof(_boxesView), missing);
            AddIfEmpty(_customersView, nameof(_customersView), missing);
            AddIfEmpty(_regularsAsset, nameof(_regularsAsset), missing);
            AddIfEmpty(_funnyGuestsAsset, nameof(_funnyGuestsAsset), missing);
            AddIfEmpty(_speechView, nameof(_speechView), missing);
            AddIfEmpty(_thoughtView, nameof(_thoughtView), missing);
            AddIfEmpty(_checkoutView, nameof(_checkoutView), missing);
            AddIfEmpty(_fallenGoodsView, nameof(_fallenGoodsView), missing);
            AddIfEmpty(_decorView, nameof(_decorView), missing);
            AddIfEmpty(_decorGridView, nameof(_decorGridView), missing);
            AddIfEmpty(_hudView, nameof(_hudView), missing);
            AddIfEmpty(_panelView, nameof(_panelView), missing);
            AddIfEmpty(_decorUiView, nameof(_decorUiView), missing);
            AddIfEmpty(_guideArrowView, nameof(_guideArrowView), missing);
            AddIfEmpty(_flyView, nameof(_flyView), missing);
            AddIfEmpty(_photoCameraView, nameof(_photoCameraView), missing);
            AddIfEmpty(_photoScreenView, nameof(_photoScreenView), missing);
            AddIfEmpty(_shopLighting, nameof(_shopLighting), missing);
            AddIfEmpty(_laundryView, nameof(_laundryView), missing);
            AddIfEmpty(_alleyView, nameof(_alleyView), missing);
            AddIfEmpty(_houseView, nameof(_houseView), missing);
            AddIfEmpty(_shopSizeView, nameof(_shopSizeView), missing);
            AddIfEmpty(_coverView, nameof(_coverView), missing);
            AddIfEmpty(_settingsView, nameof(_settingsView), missing);
            AddIfEmpty(_giftView, nameof(_giftView), missing);
            AddIfEmpty(_errandView, nameof(_errandView), missing);
            AddIfEmpty(_levelView, nameof(_levelView), missing);
            AddIfEmpty(_bookView, nameof(_bookView), missing);
            AddIfEmpty(_ledgerView, nameof(_ledgerView), missing);
            AddIfEmpty(_helperView, nameof(_helperView), missing);
            AddIfEmpty(_stockerView, nameof(_stockerView), missing);
            AddIfEmpty(_litterView, nameof(_litterView), missing);
            AddIfEmpty(_cleanerView, nameof(_cleanerView), missing);
            AddIfEmpty(_thiefView, nameof(_thiefView), missing);
            AddIfEmpty(_callView, nameof(_callView), missing);
            AddIfEmpty(_festivalView, nameof(_festivalView), missing);
            AddIfEmpty(_starsView, nameof(_starsView), missing);
            AddIfEmpty(_shopLookView, nameof(_shopLookView), missing);
            AddIfEmpty(_lookScreenView, nameof(_lookScreenView), missing);
            AddIfEmpty(_audio, nameof(_audio), missing);

            if (missing.Count > 0)
            {
                throw new InvalidOperationException("GameRoot fields not set: " + string.Join(", ", missing));
            }
        }

        private static void AddEmptySlots(Object[] slots, string field, List<string> missing)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                AddIfEmpty(slots[i], $"{field}[{i}]", missing);
            }
        }

        private static void AddIfEmpty(Object value, string field, List<string> missing)
        {
            if (value == null)
            {
                missing.Add(field);
            }
        }

#if UNITY_EDITOR
        private sealed class CalendarOfATest : IWallClock
        {
            // Noon in Vietnam.
            private const int Hour = 5;

            public CalendarOfATest(string day) =>
                UtcNow = DateTime.SpecifyKind(
                    DateTime.ParseExact(day, FestivalTuning.DateFormat, System.Globalization.CultureInfo.InvariantCulture),
                    DateTimeKind.Utc).AddHours(Hour);

            public DateTime UtcNow { get; }
        }
#endif
    }
}
