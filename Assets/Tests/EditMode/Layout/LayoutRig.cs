using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>
    /// A ShopLayout with real JSON and decor of every size. It writes down each event with what the layout says at
    /// that moment.
    /// </summary>
    /// <example><code>
    /// var rig = new LayoutRig();
    /// int id = rig.Put("decor_stool", 5, 3);
    /// </code></example>
    internal sealed class LayoutRig
    {
        /// <summary>1 x 1, standing, on floor and alley.</summary>
        public const string Stool = "decor_stool";

        /// <summary>1 x 1, standing, on floor only.</summary>
        public const string Lamp = "decor_lamp";

        /// <summary>1 wide and 2 deep, standing.</summary>
        public const string Bench = "decor_bench";

        /// <summary>2 x 2, floor layer, on floor only.</summary>
        public const string Rug = "decor_rug";

        /// <summary>1 x 1, floor layer.</summary>
        public const string Mat = "decor_mat";

        /// <summary>1 x 1, standing, on alley only.</summary>
        public const string Sign = "decor_sign";

        /// <summary>1 x 1, standing, and nobody walks through it.</summary>
        public const string Tree = "decor_tree";

        private int _ownedBefore;

        public LayoutRig(ShopMapSource source = null, bool isLoaded = true)
        {
            Layout = new ShopLayout(
                new[] { MapSamples.Build(source ?? MapSamples.Tier1()) }, Catalog(), Tuning, Json, Log);
            Layout.DecorPlaced += i =>
            {
                AssertOnFloor(i.Id, i.Origin, i.Facing);
                if (_ownedBefore > 0) Assert.AreEqual(_ownedBefore, Owned, "The item is still in the tray");
                Events.Add($"placed {i.Id} {i.DecorId} {i.Origin} {i.Facing} tray:{i.FromTray}");
            };
            Layout.DecorMoved += i =>
            {
                AssertOnFloor(i.Id, i.NewOrigin, i.NewFacing);
                Events.Add($"moved {i.Id} {i.OldOrigin} {i.OldFacing} to {i.NewOrigin} {i.NewFacing}");
            };
            Layout.DecorStowed += i =>
            {
                Assert.IsFalse(Layout.Placed.Any(piece => piece.Id == i.Id));
                Assert.AreEqual(i.DecorId, Layout.Tray[Layout.Tray.Count - 1].DecorId);
                Events.Add($"stowed {i.Id} {i.DecorId}");
            };
            Layout.TrayChanged += count =>
            {
                Assert.AreEqual(Layout.Tray.Count, count);
                _ownedBefore = Owned;
                Events.Add("tray " + count);
            };
            if (isLoaded) Layout.SetNewGame();
        }

        public FakeLog Log { get; } = new FakeLog();

        public JsonUtilityJson Json { get; } = new JsonUtilityJson();

        public FakeTuned<SharedTuning> Tuning { get; } = new FakeTuned<SharedTuning>(Numbers());

        public ShopLayout Layout { get; }

        public List<string> Events { get; } = new List<string>();

        public static SharedTuning Numbers(
            int newHearts = 10, int heartMoveCells = 2, int decorPathCost = 3, float pathClearance = 0.5f,
            int maxOwnedDecor = 150, float decorTransitionTime = 0.5f, float trayHeight = 112f,
            float flyTime = 0.25f, float dragThreshold = 12f) =>
            new SharedTuning(
                newHearts, heartMoveCells, decorPathCost, pathClearance, maxOwnedDecor, decorTransitionTime,
                trayHeight, flyTime, dragThreshold);

        /// <param name="cannotTurn">This item cannot be turned.</param>
        public static ItemCatalog Catalog(string cannotTurn = null)
        {
            DecorSource bench = CatalogSamples.Decor(Bench);
            bench.Depth = 2;
            DecorSource rug = CatalogSamples.Decor(Rug);
            rug.Width = rug.Depth = 2;
            rug.Layer = DecorLayer.Floor;
            rug.AllowedCells = PlaceableCells.Floor;
            DecorSource mat = CatalogSamples.Decor(Mat);
            mat.Layer = DecorLayer.Floor;
            DecorSource lamp = CatalogSamples.Decor(Lamp);
            lamp.AllowedCells = PlaceableCells.Floor;
            DecorSource sign = CatalogSamples.Decor(Sign);
            sign.AllowedCells = PlaceableCells.Alley;

            DecorSource tree = CatalogSamples.Decor(Tree);
            tree.BlocksPath = true;

            var items = new List<DecorSource> { CatalogSamples.Decor(Stool), lamp, bench, rug, mat, sign, tree };
            foreach (DecorSource item in items) item.CanRotate = item.Id != cannotTurn;
            var problems = new List<DataProblem>();
            ItemCatalog catalog = CatalogRules.Build(new List<GoodSource>(), items, problems);
            Assert.IsFalse(problems.Any(problem => problem.Severity == Severity.Error));
            return catalog;
        }

        /// <summary>Buys a piece, puts it on the floor and forgets the events. Returns its number.</summary>
        public int Put(string decorId, int x, int z, Facing facing = Facing.Deg0, int price = 30)
        {
            Assert.IsTrue(Layout.AddToTray(decorId, price).Ok);
            LayoutResult result = Layout.PlaceFromTray(Layout.Tray.Count - 1, new Cell(x, z), facing);
            Assert.AreEqual(LayoutFail.None, result.Fail);
            Events.Clear();
            return result.PlacedId;
        }

        public PlacedDecor Piece(int id) => Layout.Placed.Single(piece => piece.Id == id);

        /// <summary>Everything the layout holds, as text: the pieces, the tray, the grid and the next number.</summary>
        public string Snapshot()
        {
            string grid = string.Concat(
                from z in Enumerable.Range(0, Layout.Depth)
                from x in Enumerable.Range(0, Layout.Width)
                select Layout.HasStandingDecor(new Cell(x, z)) ? 'O' : '-');
            string rugs = string.Concat(
                from z in Enumerable.Range(0, Layout.Depth)
                from x in Enumerable.Range(0, Layout.Width)
                select Layout.IsValid(Mat, new Cell(x, z), Facing.Deg0) ? 'O' : '-');
            return Layout.Capture() + "\n" + grid + "\n" + rugs;
        }

        private int Owned => Layout.Placed.Count + Layout.Tray.Count;

        // A listener must already read the new state.
        private void AssertOnFloor(int id, Cell origin, Facing facing)
        {
            Assert.AreEqual(origin, Piece(id).Origin);
            Assert.AreEqual(facing, Piece(id).Facing);
            Assert.IsTrue(
                Layout.PlacedIdAt(origin, DecorLayer.Floor) == id
                || Layout.PlacedIdAt(origin, DecorLayer.Standing) == id);
        }
    }
}
