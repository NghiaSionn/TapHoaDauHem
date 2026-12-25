using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Save;
using UnityEditor;

namespace TapHoa.Tests.EditMode.Layout
{
    /// <summary>Shop-layout story 003: the save section of the layout.</summary>
    public class ShopLayoutSaveTests
    {
        private const string EmptySave =
            "{\"v\":1,\"map\":\"map_tier1\",\"width\":16,\"depth\":9,\"next_id\":7,\"placed\":[],\"tray\":[]}";

        // AC-1

        [Test]
        public void TryRestore_CapturedLayout_IsTheSameLayout()
        {
            var original = new LayoutRig();
            original.Put(LayoutRig.Bench, 5, 4, Facing.Deg90, price: 80);
            original.Put(LayoutRig.Stool, 0, 6, Facing.Deg180, price: 31);
            original.Layout.Stow(original.Put(LayoutRig.Lamp, 0, 4));
            original.Put(LayoutRig.Rug, 5, 4, Facing.Deg270, price: 70);
            original.Put(LayoutRig.Sign, 14, 5, price: 0);
            original.Put(LayoutRig.Stool, 11, 7);
            original.Layout.SpendHeart(2);
            original.Layout.AddToTray(LayoutRig.Stool, 41);
            original.Layout.AddToTray(LayoutRig.Bench, 81);
            var copy = new LayoutRig(isLoaded: false);

            bool isRestored = copy.Layout.TryRestore(original.Layout.Capture(), new LoadReport());

            Assert.IsTrue(isRestored);
            Assert.AreEqual(original.Snapshot(), copy.Snapshot());
            CollectionAssert.AreEqual(original.Layout.Placed, copy.Layout.Placed);
            CollectionAssert.AreEqual(original.Layout.Tray, copy.Layout.Tray);
            Assert.AreEqual(5, copy.Layout.Placed.Count);
            Assert.AreEqual(3, copy.Layout.Tray.Count);
            Assert.AreEqual(9, copy.Piece(2).HeartsLeft);
            Assert.AreEqual(7, copy.Layout.PlaceFromTray(0, new Cell(0, 5), Facing.Deg0).PlacedId);
        }

        [Test]
        public void Capture_Layout_HasTheFieldsOfTheAdr()
        {
            var rig = new LayoutRig();
            rig.Put(LayoutRig.Bench, 5, 4, Facing.Deg90, price: 80);
            rig.Layout.AddToTray(LayoutRig.Stool, 41);

            Assert.AreEqual(
                "{\"v\":1,\"map\":\"map_tier1\",\"width\":16,\"depth\":9,\"next_id\":2,\"placed\":[{\"id\":1," +
                "\"item\":\"decor_bench\",\"x\":5,\"z\":4,\"dir\":90,\"paid\":80,\"hearts\":10}]," +
                "\"tray\":[{\"item\":\"decor_stool\",\"paid\":41}]}",
                rig.Layout.Capture());
        }

        [Test]
        public void Section_KeyAndOrder_AreTheOnesOfTheAdr()
        {
            ShopLayout layout = new LayoutRig(isLoaded: false).Layout;

            Assert.AreEqual("layout", layout.Key);
            Assert.AreEqual(30, layout.LoadOrder);
            Assert.IsTrue(layout.CanRestoreFromBackup);
        }

        [Test]
        public void Capture_AsMuchAsFits_StaysUnderTenKilobytes()
        {
            var rig = new LayoutRig();
            ShopLayoutTests.FillWithStools(rig, 70);
            for (int i = 0; i < 17; i++) rig.Put(LayoutRig.Mat, i % 12, 4 + i / 12, price: 999);
            for (int i = 0; i < 63; i++) rig.Layout.AddToTray(LayoutRig.Bench, 999);
            Assert.AreEqual(150, rig.Layout.Placed.Count + rig.Layout.Tray.Count);

            // As long as they get: the longest ID of the game, the longest angle, numbers after years of moving.
            string longest = AssetDatabase.FindAssets("t:DecorAsset", new[] { "Assets/TapHoa/Data" })
                .Select(guid => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderByDescending(id => id.Length).First();
            string json = Regex.Replace(rig.Layout.Capture(), "decor_[a-z]+", longest)
                .Replace("\"dir\":0", "\"dir\":270").Replace("\"paid\":30,", "\"paid\":999,");
            json = Regex.Replace(json, "\"id\":\\d+", "\"id\":9999");

            Assert.Less(Encoding.UTF8.GetByteCount(json), 10_240);
        }

        [Test]
        public void SaveService_LayoutDamagedInTheMainFile_TakesOnlyTheLayoutFromTheBackup()
        {
            var source = new LayoutRig();
            for (int i = 0; i < 4; i++) source.Put(LayoutRig.Stool, i, 4);
            var layout = new LayoutRig(isLoaded: false);
            var save = new SaveRig(layout.Layout);
            save.Storage.Files[SaveFile.Main] = save.FileText(SaveRig.Money(90), ("layout", "{\"v\":1,\"map"));
            save.Storage.Files[SaveFile.Backup] =
                save.FileText(SaveRig.Money(50), ("layout", source.Layout.Capture()));

            save.Start();

            Assert.AreEqual(90, save.Wallet.Balance);
            Assert.AreEqual(4, layout.Layout.Placed.Count);
            Assert.AreEqual(source.Snapshot(), layout.Snapshot());
        }

        [Test]
        public void SaveService_ItemThatIsGone_PaysItBackIntoTheWallet()
        {
            var layout = new LayoutRig(isLoaded: false);
            var save = new SaveRig(layout.Layout);
            save.Storage.Files[SaveFile.Main] = save.FileText(
                SaveRig.Money(90, decorSpent: 60), ("layout", Save(new[] { Piece(1, "decor_gone", 5, 4, 60) })));

            save.Start();

            Assert.AreEqual(150, save.Wallet.Balance);
            Assert.IsEmpty(layout.Layout.Placed);
        }

        // AC-2

        [Test]
        public void TryRestore_ItemsThatAreGone_AreRefundedAndLeftOut()
        {
            string json = Save(
                new[] { Piece(1, "decor_gone", 5, 4, 60), Piece(2, LayoutRig.Stool, 6, 4, 30) },
                Item("decor_gone", 25), Item(LayoutRig.Lamp, 90), Item(null, 7));

            (LayoutRig rig, LoadReport report) = Restore(json);

            CollectionAssert.AreEqual(new[] { 2 }, rig.Layout.Placed.Select(p => p.Id));
            CollectionAssert.AreEqual(new[] { LayoutRig.Lamp }, rig.Layout.Tray.Select(i => i.DecorId));
            Assert.AreEqual(92, report.Refund);
            Assert.AreEqual(212, report.LoadedDecorValue);
            Assert.AreEqual(120, report.KeptDecorValue);
        }

        [Test]
        public void TryRestore_GoneItemWithANegativePrice_TakesNoMoney()
        {
            string json = Save(new[] { Piece(1, "decor_gone", 5, 4, -50) }, Item("decor_gone", -50));

            Assert.AreEqual(0, Restore(json).Report.Refund);
        }

        // 300 pieces at the highest price are more than an int holds.
        [Test]
        public void TryRestore_TooMuchValueForANumber_StopsAtTheLargest()
        {
            string json = Save(
                new string[0], Enumerable.Repeat(Item(LayoutRig.Stool, 9_999_999), 300).ToArray());

            LoadReport report = Restore(json).Report;

            Assert.AreEqual(int.MaxValue, report.LoadedDecorValue);
            Assert.AreEqual(int.MaxValue, report.KeptDecorValue);
        }

        [Test]
        public void TryRestore_PiecesWithoutAPlace_GoBehindTheTrayWithoutRefund()
        {
            string json = Save(
                new[]
                {
                    Piece(3, LayoutRig.Stool, 4, 3, 33), Piece(1, LayoutRig.Lamp, 40, 4, 11),
                    Piece(2, LayoutRig.Sign, 5, 4, 22), Piece(4, LayoutRig.Stool, 5, 4, 44),
                },
                Item(LayoutRig.Bench, 80));

            (LayoutRig rig, LoadReport report) = Restore(json);

            CollectionAssert.AreEqual(new[] { 4 }, rig.Layout.Placed.Select(p => p.Id));
            CollectionAssert.AreEqual(new[] { 80, 11, 22, 33 }, rig.Layout.Tray.Select(i => i.PricePaid));
            Assert.AreEqual(0, report.Refund);
            Assert.AreEqual(190, report.LoadedDecorValue);
            Assert.AreEqual(190, report.KeptDecorValue);
        }

        [Test]
        public void TryRestore_TwoPiecesOnOneCell_KeepsTheLowerNumber()
        {
            string json = Save(new[] { Piece(9, LayoutRig.Bench, 5, 4, 9), Piece(3, LayoutRig.Stool, 5, 5, 3) });

            LayoutRig rig = Restore(json).Rig;

            CollectionAssert.AreEqual(new[] { 3 }, rig.Layout.Placed.Select(p => p.Id));
            Assert.AreEqual(LayoutRig.Bench, rig.Layout.Tray.Single().DecorId);
            Assert.IsFalse(rig.Layout.HasStandingDecor(new Cell(5, 4)));
        }

        [Test]
        public void TryRestore_MoreThanTheLimit_KeepsAllAndTakesNoMore()
        {
            string json = Save(
                new[] { Piece(1, LayoutRig.Stool, 5, 4, 1) },
                Enumerable.Repeat(Item(LayoutRig.Stool, 1), 159).ToArray());

            LayoutRig rig = Restore(json).Rig;

            Assert.AreEqual(160, rig.Layout.OwnedCount(LayoutRig.Stool));
            Assert.AreEqual(LayoutFail.TooManyOwned, rig.Layout.AddToTray(LayoutRig.Stool, 1).Fail);
        }

        // AC-3

        [TestCase(0, Facing.Deg0)]
        [TestCase(44, Facing.Deg0)]
        [TestCase(45, Facing.Deg90)]
        [TestCase(100, Facing.Deg90)]
        [TestCase(180, Facing.Deg180)]
        [TestCase(300, Facing.Deg270)]
        [TestCase(350, Facing.Deg0)]
        [TestCase(-90, Facing.Deg270)]
        [TestCase(-10, Facing.Deg0)]
        [TestCase(720, Facing.Deg0)]
        [TestCase(int.MinValue, Facing.Deg270)]
        public void TryRestore_BrokenAngle_IsRoundedToTheNearest(int degrees, Facing expected)
        {
            string json = Save(new[] { Piece(1, LayoutRig.Stool, 5, 4, 1, degrees) });

            Assert.AreEqual(expected, Restore(json).Rig.Piece(1).Facing);
        }

        [TestCase("-50", 0)]
        [TestCase("\"abc\"", 0)]
        [TestCase("999999999", 9_999_999)]
        public void TryRestore_BrokenPrice_IsRepairedOnTheFloorAndInTheTray(string saved, int expected)
        {
            string json = Save(new[] { Piece(1, LayoutRig.Stool, 5, 4, 77) }, Item(LayoutRig.Lamp, 77))
                .Replace("\"paid\":77", "\"paid\":" + saved);

            (LayoutRig rig, LoadReport report) = Restore(json);

            Assert.AreEqual(expected, rig.Piece(1).PricePaid);
            Assert.AreEqual(expected, rig.Layout.Tray[0].PricePaid);
            Assert.AreEqual(expected * 2, report.LoadedDecorValue);
        }

        [TestCase("\"hearts\":25", 10)]
        [TestCase("\"hearts\":-3", 0)]
        [TestCase("\"hearts\":4", 4)]
        [TestCase("\"other\":4", 0)]
        public void TryRestore_BrokenHearts_AreClampedOrZero(string saved, int expected)
        {
            string json = Save(new[] { Piece(1, LayoutRig.Stool, 5, 4, 1) }).Replace("\"hearts\":5", saved);

            Assert.AreEqual(expected, Restore(json).Rig.Piece(1).HeartsLeft);
        }

        [Test]
        public void TryRestore_TakenOrBrokenNumbers_GetTheNextFreeOnes()
        {
            string json = Save(new[]
            {
                Piece(4, LayoutRig.Stool, 0, 4, 1), Piece(4, LayoutRig.Stool, 1, 4, 2),
                Piece(0, LayoutRig.Stool, 2, 4, 3), Piece(int.MaxValue, LayoutRig.Stool, 3, 4, 4),
                Piece(20, LayoutRig.Stool, 4, 4, 5), Piece(-1, LayoutRig.Stool, 5, 4, 6),
            });

            LayoutRig rig = Restore(json).Rig;

            CollectionAssert.AreEqual(
                new[] { "4:1", "20:5", "21:2", "22:3", "23:4", "24:6" },
                rig.Layout.Placed.Select(p => $"{p.Id}:{p.PricePaid}"));
            Assert.AreEqual(25, rig.Put(LayoutRig.Stool, 6, 4));
        }

        [TestCase("\"next_id\":3", 6)]
        [TestCase("\"next_id\":50", 50)]
        [TestCase("\"next_id\":-1", 6)]
        [TestCase("\"next_id\":2147483647", 6)]
        [TestCase("\"other\":1", 6)]
        public void TryRestore_NextNumber_IsAboveEveryPiece(string saved, int expected)
        {
            string json = Save(new[] { Piece(5, LayoutRig.Stool, 0, 4, 1) }).Replace("\"next_id\":1", saved);

            Assert.AreEqual(expected, Restore(json).Rig.Put(LayoutRig.Stool, 6, 4));
        }

        [TestCase("\"map\":\"map_old\"")]
        [TestCase("\"map\":\"map_tier1\"")]
        public void TryRestore_OtherMapOrSize_UsesTheMapOfTheGameAndWarns(string map)
        {
            string json = Save(new[] { Piece(1, LayoutRig.Stool, 5, 4, 1), Piece(2, LayoutRig.Lamp, 18, 4, 2) })
                .Replace("\"map\":\"map_tier1\"", map).Replace("\"width\":16", "\"width\":20");

            LayoutRig rig = Restore(json).Rig;

            Assert.AreEqual(16, rig.Layout.Width);
            Assert.AreEqual(1, rig.Layout.Placed.Count);
            Assert.AreEqual(1, rig.Layout.Tray.Count);
            Assert.AreEqual(1, rig.Log.Warnings.Count);
            StringAssert.Contains("\"map\":\"map_tier1\",\"width\":16", rig.Layout.Capture());
        }

        [Test]
        public void TryRestore_SaveFromBeforeThePavement_KeepsEveryPieceInItsPlace()
        {
            var old = new LayoutRig();
            old.Put(LayoutRig.Bench, 5, 4, Facing.Deg90, price: 80);
            old.Put(LayoutRig.Stool, 7, 0); // where the way in is now
            ShopMap street = MapSamples.Build(MapSamples.StreetTier1());
            var layout = new ShopLayout(new[] { street }, LayoutRig.Catalog(), old.Tuning, old.Json, old.Log);

            Assert.IsTrue(layout.TryRestore(old.Layout.Capture(), new LoadReport()));

            PlacedDecor bench = layout.Placed.Single();
            Assert.AreEqual(new Cell(5, 6), bench.Origin);
            Assert.AreEqual(old.Layout.CellCenter(new Cell(5, 4)), layout.CellCenter(bench.Origin));
            Assert.AreEqual(LayoutRig.Stool, layout.Tray.Single().DecorId);
        }

        [Test]
        public void TryRestore_SaveOnTheMapOfTheGame_MovesNothing()
        {
            var tools = new LayoutRig();
            ShopLayout Make() => new ShopLayout(
                new[] { MapSamples.Build(MapSamples.StreetTier1()) }, LayoutRig.Catalog(), tools.Tuning, tools.Json,
                tools.Log);
            ShopLayout first = Make();
            first.SetNewGame();
            first.AddToTray(LayoutRig.Stool, 31);
            Assert.IsTrue(first.PlaceFromTray(0, new Cell(4, 0), Facing.Deg0).Ok, "On the pavement beside the door");
            ShopLayout second = Make();

            Assert.IsTrue(second.TryRestore(first.Capture(), new LoadReport()));

            CollectionAssert.AreEqual(first.Placed, second.Placed);
        }

        [Test]
        public void TryRestore_SecondMapSaved_IsLoadedOnThatMap()
        {
            ShopMapSource second = MapSamples.Room("SSS", "SLS");
            second.Id = "map_tier2";
            var rig = new LayoutRig();
            var layout = new ShopLayout(
                new[] { MapSamples.Build(MapSamples.Tier1()), MapSamples.Build(second) }, LayoutRig.Catalog(),
                rig.Tuning, rig.Json, rig.Log);

            Assert.IsTrue(layout.TryRestore(
                "{\"v\":1,\"map\":\"map_tier2\",\"width\":3,\"depth\":2}", new LoadReport()));

            Assert.AreEqual(3, layout.Width);
            Assert.IsEmpty(layout.Placed);
            Assert.IsEmpty(layout.Tray);
            Assert.IsEmpty(rig.Log.Warnings);
        }

        // AC-4

        [Test]
        public void TryRestore_GoodSave_RaisesNoEvent()
        {
            LayoutRig rig = Restore(Save(
                new[] { Piece(1, LayoutRig.Stool, 5, 4, 1), Piece(2, LayoutRig.Stool, 5, 4, 1) },
                Item(LayoutRig.Lamp, 1))).Rig;

            Assert.IsEmpty(rig.Events);
            Assert.IsEmpty(rig.Log.Errors);
        }

        [TestCase("")]
        [TestCase("{\"v\":1,\"map")]
        [TestCase("{}")]
        [TestCase("{\"v\":2,\"map\":\"map_tier1\"}")]
        [TestCase("{\"map\":\"map_tier1\"}")]
        [TestCase("{\"v\":1}")]
        [TestCase("{\"v\":1,\"map\":\"\"}")]
        public void TryRestore_DamagedSave_IsRefusedAndNothingIsLoaded(string json)
        {
            var rig = new LayoutRig(isLoaded: false);
            var report = new LoadReport();

            Assert.IsFalse(rig.Layout.TryRestore(json, report));

            Assert.AreEqual(0, rig.Layout.Width);
            Assert.AreEqual(0, report.LoadedDecorValue);
            rig.Layout.SetDamaged();
            Assert.AreEqual(16, rig.Layout.Width);
            Assert.IsEmpty(rig.Layout.Placed);
            Assert.IsEmpty(rig.Layout.Tray);
            Assert.IsEmpty(rig.Events);
        }

        [Test]
        public void TryRestore_AlreadyLoaded_IsRefusedAndChangesNothing()
        {
            var rig = new LayoutRig();
            rig.Put(LayoutRig.Stool, 5, 4);
            string before = rig.Snapshot();
            var report = new LoadReport();

            Assert.IsFalse(rig.Layout.TryRestore(Save(new[] { Piece(1, "decor_gone", 1, 4, 60) }), report));

            Assert.AreEqual(before, rig.Snapshot());
            Assert.AreEqual(0, report.Refund);
            Assert.IsEmpty(rig.Events);
        }

        [Test]
        public void SetNewGame_AlreadyLoaded_KeepsTheDecorAndLogsAnError()
        {
            var rig = new LayoutRig();
            rig.Put(LayoutRig.Stool, 5, 4);

            rig.Layout.SetNewGame();

            Assert.IsTrue(rig.Layout.HasStandingDecor(new Cell(5, 4)));
            Assert.AreEqual(1, rig.Log.Errors.Count);
        }

        [Test]
        public void SetNewGame_FirstTime_IsAnEmptyShopOnTheFirstMap()
        {
            var rig = new LayoutRig();

            StringAssert.StartsWith(EmptySave.Replace("\"next_id\":7", "\"next_id\":1"), rig.Snapshot());
        }

        private static (LayoutRig Rig, LoadReport Report) Restore(string json)
        {
            var rig = new LayoutRig(isLoaded: false);
            var report = new LoadReport();
            Assert.IsTrue(rig.Layout.TryRestore(json, report));
            return (rig, report);
        }

        private static string Save(string[] placed, params string[] tray) =>
            "{\"v\":1,\"map\":\"map_tier1\",\"width\":16,\"depth\":9,\"next_id\":1,\"placed\":["
            + string.Join(",", placed) + "],\"tray\":[" + string.Join(",", tray) + "]}";

        private static string Piece(int id, string item, int x, int z, int paid, int degrees = 0) =>
            $"{{\"id\":{id},\"item\":\"{item}\",\"x\":{x},\"z\":{z},\"dir\":{degrees},\"paid\":{paid},\"hearts\":5}}";

        private static string Item(string item, int paid) => $"{{\"item\":\"{item}\",\"paid\":{paid}}}";
    }
}
