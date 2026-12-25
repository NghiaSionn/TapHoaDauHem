using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>
    /// The decorate mode with the real shop, session, finger and screen places. The camera looks straight down: a cell is
    /// 30 x 25 dp on a screen of 640 x 360 dp with 2 pixels per dp. The test gives every position in dp. Each event and
    /// each change of the shop is written down as text.
    /// </summary>
    /// <example><code>
    /// var rig = new DecorRig();
    /// int id = rig.Layout.Put(LayoutRig.Stool, 2, 4);
    /// rig.Start();
    /// rig.Drag(rig.CellAt(2, 4), rig.FingerFor(5, 5));
    /// </code></example>
    internal sealed class DecorRig : ICameraView, ICameraRig, IDecorScreen, IGamePause, IComputerPanel
    {
        public const float PixelsPerDp = 2f;

        private static readonly Vector2 CellSize = new Vector2(30f, 25f);
        private static readonly Vector2 Corner = new Vector2(20f, 120f);

        private readonly List<string> _events = new List<string>();

        public DecorRig(bool isLoaded = true)
        {
            Layout.Layout.DecorPlaced += e => Write($"place {Name(e.DecorId)} {e.Origin} {e.Facing} paid {PriceOf(e.Id)}");
            Layout.Layout.DecorMoved += e => Write(
                e.OldOrigin.Equals(e.NewOrigin) ? $"turn to {e.NewFacing}" : $"move {e.NewOrigin} {e.NewFacing}");
            Layout.Layout.DecorStowed += e => Write($"stow {Name(e.DecorId)}");
            Screen.PixelsPerDp = PixelsPerDp;
            Screen.SizePixels = new Vector2(640f, 360f) * PixelsPerDp;
            Saves.IsLoaded = isLoaded;
            Places = new DecorScreenLayout(Screen, Tuning, Layout.Tuning);
            Wallet = new Wallet(Log, Money, new JsonUtilityJson());
            var input = new DecorDragInput(Finger, Places, Layout.Layout);
            Mode = new DecorateMode(
                input, Places, this, Screen, this, this, Layout.Layout, Layout.Layout, Session, this, this,
                Catalog, Saves, Time, Tuning, Layout.Tuning,
                new DecorResale(Layout.Layout, Layout.Layout, Wallet, Money), Log);
            input.ReadScrollFrom(() => Mode.TrayScroll);
            Session.Entered += () => Write("entered");
            Session.Exited += () => Write("exited");
            Mode.ItemLifted += id => Write($"lifted {Name(id)}");
            Mode.DecorDropped += e => Write($"dropped {Name(e.DecorId)} {(e.FromTray ? "from tray" : "from floor")}");
            Mode.DropRejected += e => Write($"rejected {Name(e.DecorId)}");
            Mode.Rotated += e => Write(e.IsRejected ? "turn rejected" : "turned");
            Mode.DecorPutAway += id => Write($"put away {Name(id)}");
            Mode.DecorSold += e => Write($"sold {Name(e.DecorId)} for {e.Amount}");
        }

        public LayoutRig Layout { get; } = new LayoutRig();

        public ItemCatalog Catalog { get; } = LayoutRig.Catalog(cannotTurn: LayoutRig.Lamp);

        public FakeScreen Screen { get; } = new FakeScreen();

        public FakeSaveService Saves { get; } = new FakeSaveService();

        public FakeRealTime Time { get; } = new FakeRealTime();

        public FakeLog Log { get; } = new FakeLog();

        public FakeTuned<DecorateTuning> Tuning { get; } = new FakeTuned<DecorateTuning>(Numbers());

        public FakeTuned<MoneyTuning> Money { get; } = new FakeTuned<MoneyTuning>(new MoneyTuning(60));

        public Wallet Wallet { get; }

        public FingerCapture Finger { get; } = new FingerCapture();

        public DecorSession Session { get; } = new DecorSession();

        public DecorScreenLayout Places { get; }

        public DecorateMode Mode { get; }

        public bool IsSettled { get; set; } = true;

        public static DecorateTuning Numbers(float takeAngle = 45f) => new DecorateTuning(
            56f, 0.35f, takeAngle, 48f, 72f, 16f, 0.25f, 0.2f, 0.3f, 0.1f, 0.15f, 0.55f, 0.35f, 0.6f);

        /// <summary>The middle of a cell on the screen, in dp.</summary>
        public Vector2 CellAt(int x, int z) => Corner + new Vector2(x + 0.5f, z + 0.5f) * CellSize;

        /// <summary>Where the finger must be to hold a piece over a cell: 56 dp under it.</summary>
        public Vector2 FingerFor(int x, int z) => CellAt(x, z) - new Vector2(0f, 56f);

        /// <summary>The middle of a slot of the tray, in dp.</summary>
        public Vector2 Slot(int index) => Places.SlotCenter(index, Mode.TrayScroll) / PixelsPerDp;

        /// <summary>Goes into the mode and forgets what was written down on the way.</summary>
        public void Start()
        {
            Mode.TryEnter();
            Mode.Tick();
            TakeEvents();
            Saves.Requests.Clear();
        }

        public void Down(Vector2 dp, int pointer = 1) => Finger.TryPress(pointer, dp * PixelsPerDp);

        public void MoveTo(Vector2 dp, int pointer = 1) => Finger.Move(pointer, dp * PixelsPerDp);

        public void Up(Vector2 dp, bool isCancelled = false, int pointer = 1) =>
            Finger.Release(pointer, dp * PixelsPerDp, isCancelled);

        /// <summary>The mode sees the finger, and a thirtieth of a second goes by.</summary>
        public void Tick(double seconds = 1.0 / 30)
        {
            Time.RealTime += seconds;
            Mode.Tick();
        }

        /// <summary>Down at one place and dragged to another, still down.</summary>
        public void Hold(Vector2 from, Vector2 to)
        {
            Down(from);
            Tick();
            MoveTo(to);
            Tick();
        }

        /// <summary>Out of the first slot of the tray, straight up at first, and on to a place. Still down.</summary>
        public void HoldFromTray(Vector2 to)
        {
            Hold(Slot(0), Slot(0) + new Vector2(0f, 20f));
            MoveTo(to);
            Tick();
        }

        /// <summary>A whole drag.</summary>
        public void Drag(Vector2 from, Vector2 to)
        {
            Hold(from, to);
            Up(to);
            Tick();
        }

        /// <summary>A tap of 0.1 s without any way.</summary>
        public void Tap(Vector2 dp)
        {
            Down(dp);
            Tick();
            Up(dp);
            Tick(0.1);
        }

        /// <summary>Everything that happened since the last call.</summary>
        public string TakeEvents()
        {
            string all = string.Join(", ", _events);
            _events.Clear();
            return all;
        }

        // The camera.

        float ICameraView.YawDegrees => 0f;

        CameraPose ICameraRig.Pose => default;

        bool ICameraView.TryScreenToFloor(Vector2 screen, out Vector2 floor)
        {
            Vector2 cell = (screen / PixelsPerDp - Corner) / CellSize;
            floor = Layout.Layout.CellCenter(default) + (cell - new Vector2(0.5f)) * ShopMap.CellSize;
            return true;
        }

        Vector2 ICameraView.FloorToScreen(Vector2 floor, float height) => throw new NotSupportedException();

        // The pieces are as wide as their cells and 20 dp high.
        void IDecorScreen.FillHitAreas(List<DecorHitArea> into)
        {
            into.Clear();
            foreach (PlacedDecor piece in Layout.Layout.Placed)
            {
                Catalog.TryGetDecor(piece.DecorId, out DecorDef decor);
                (int width, _) = DecorFootprint.Size(decor, piece.Facing);
                Vector2 left = CellAt(piece.Origin.X, piece.Origin.Z) - new Vector2(CellSize.X / 2f, 10f);
                into.Add(new DecorHitArea(
                    piece.Id, decor.Layer == DecorLayer.Standing, left * PixelsPerDp,
                    (left + new Vector2(CellSize.X * width, 20f)) * PixelsPerDp));
            }
        }

        // The clock and the panel.

        void IGamePause.AddPause(PauseReason reason) => Write($"pause {reason}");

        void IGamePause.RemovePause(PauseReason reason) => Write($"unpause {reason} after {Saves.Requests.Count} saves");

        PanelState IComputerPanel.State => PanelState.Closed;

        bool IComputerPanel.IsOpen => false;

        PanelTab IComputerPanel.Tab => PanelTab.Goods;

        void IComputerPanel.Close() => Write("panel closed");

        private static string Name(string decorId) => decorId.Substring("decor_".Length);

        private int PriceOf(int id) => Layout.Layout.Placed.Single(piece => piece.Id == id).PricePaid;

        private void Write(string text) => _events.Add(text);
    }
}
