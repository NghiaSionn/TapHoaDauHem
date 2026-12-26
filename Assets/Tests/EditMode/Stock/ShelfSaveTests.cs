using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Save;

namespace TapHoa.Tests.EditMode.Stock
{
    /// <summary>Shelves story 003: a new shop, saving and loading.</summary>
    public class ShelfSaveTests
    {
        // AC-1

        [Test]
        public void SetNewGame_EveryShelf_HasThreeUnitsAtTheCatalogPrice()
        {
            var rig = new ShelfRig(isNewGame: true);

            CollectionAssert.AreEqual(
                new[] { "3x3", "3x6", "3x4", "3x1" }, rig.Shelves.All.Select(shelf => rig.Lots(shelf.Id)));
            Assert.IsTrue(rig.Shelves.All.All(shelf => shelf.OnShelf == 3 && shelf.Level == StockLevel.Stocked));
            rig.Wait(5);
            Assert.IsEmpty(rig.Events);
        }

        [Test]
        public void SetNewGame_NoStartStock_IsEmpty()
        {
            var rig = new ShelfRig(isLoaded: false);
            rig.Tuning.Value = new ShelfTuning(12, 6, 3, 0);

            rig.Shelves.SetNewGame();

            Assert.AreEqual("on:0 held:0 free:12 Empty", rig.State());
        }

        [Test]
        public void SetNewGame_GoodsThatAreGone_StayEmpty()
        {
            var rig = new ShelfRig(isNewGame: true, withoutGood: ShelfRig.NoodleGood);

            Assert.AreEqual("on:0 held:0 free:12 Empty", rig.State());
            Assert.AreEqual("on:3 held:0 free:9 Stocked", rig.State(ShelfRig.Soda));
        }

        // AC-2

        [Test]
        public void TryRestore_CapturedShelves_PutsHeldUnitsBack()
        {
            var rig = new ShelfRig();
            rig.Stock(1);
            rig.Stock(1, cost: 4);
            rig.Stock(5, cost: 5);
            rig.Take();
            rig.Take();
            Assert.AreEqual("on:5 held:2 free:5 Stocked", rig.State());

            string json = rig.Shelves.Capture();
            Assert.AreEqual("on:5 held:2 free:5 Stocked", rig.State());
            var copy = new ShelfRig(isLoaded: false);
            var report = new LoadReport();
            Assert.IsTrue(copy.Shelves.TryRestore(json, report));

            Assert.AreEqual("on:7 held:0 free:5 Stocked", copy.State());
            Assert.AreEqual("1x3, 1x4, 5x5", copy.Lots());
            Assert.AreEqual(0, report.Refund);
            copy.Wait(5);
            Assert.IsEmpty(copy.Events);
        }

        [Test]
        public void Capture_Shelves_HasTheFieldsOfTheAdr()
        {
            var rig = new ShelfRig();
            rig.Stock(2);

            Assert.AreEqual(
                "{\"v\":1,\"lots\":[{\"shelf\":\"shelf_noodle\",\"good\":\"good_noodle\",\"count\":2,\"cost\":3}],"
                + "\"types\":[{\"shelf\":\"shelf_noodle\",\"good\":\"good_noodle\"},"
                + "{\"shelf\":\"shelf_soda\",\"good\":\"good_soda\"},"
                + "{\"shelf\":\"shelf_snack\",\"good\":\"good_snack\"},"
                + "{\"shelf\":\"shelf_candy\",\"good\":\"good_candy\"}],"
                + "\"places\":[]}",
                rig.Shelves.Capture());
            Assert.AreEqual("shelves", rig.Shelves.Key);
            Assert.AreEqual(40, rig.Shelves.LoadOrder);
            Assert.IsFalse(rig.Shelves.CanRestoreFromBackup);
        }

        [Test]
        public void TryRestore_AfterAGame_ForgetsHandsAndFlights()
        {
            var rig = new ShelfRig();
            rig.Stock(4);
            Ticket ticket = rig.Take();
            rig.Events.Clear();

            rig.Shelves.TryRestore(Save(Lot(ShelfRig.Noodle, 5, 3)), new LoadReport());

            Assert.AreEqual("on:5 held:0 free:7 Stocked", rig.State());
            Assert.IsFalse(rig.Shelves.MarkSold(ticket));
            rig.Wait(1);
            Assert.IsEmpty(rig.Events);
        }

        // AC-3

        [Test]
        public void TryRestore_ShelfThatIsGone_IsPaidBack() =>
            Assert.AreEqual(6, Restore(Save(Lot("shelf_tea", 3, 2)), out _).Refund);

        [Test]
        public void TryRestore_MoreThanFits_KeepsTheOldestAndPaysTheRest()
        {
            LoadReport report = Restore(
                Save(Lot(ShelfRig.Noodle, 10, 3), Lot(ShelfRig.Noodle, 5, 4)), out ShelfRig rig);

            Assert.AreEqual("10x3, 2x4", rig.Lots());
            Assert.AreEqual("on:12 held:0 free:0 Stocked", rig.State());
            Assert.AreEqual(12, report.Refund);
        }

        [Test]
        public void TryRestore_GoodsThatAreGone_ArePaidBackAndCannotBeAdded()
        {
            var rig = new ShelfRig(withoutGood: ShelfRig.NoodleGood);
            var report = new LoadReport();

            Assert.IsTrue(rig.Shelves.TryRestore(Save(Lot(ShelfRig.Noodle, 4, 3)), report));

            Assert.AreEqual(12, report.Refund);
            Assert.AreEqual("on:0 held:0 free:12 Empty", rig.State());
            Assert.IsFalse(rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.NoodleGood, 3, out _));
        }

        [Test]
        public void TryRestore_ShelfSellsSomethingElseNow_IsPaidBack()
        {
            LoadReport report = Restore(Save(Lot(ShelfRig.Soda, 4, 3)), out ShelfRig rig);

            Assert.AreEqual(12, report.Refund);
            Assert.AreEqual("on:0 held:0 free:12 Empty", rig.State(ShelfRig.Soda));
        }

        [Test]
        public void TryRestore_BrokenLots_AreDroppedWithoutMoney()
        {
            LoadReport report = Restore(
                Save(
                    Lot(ShelfRig.Noodle, 2, 3), Lot(ShelfRig.Noodle, -1, 3),
                    "{\"shelf\":\"shelf_noodle\",\"good\":\"good_noodle\",\"count\":2}",
                    "{\"shelf\":\"shelf_noodle\",\"good\":\"good_noodle\",\"cost\":2}", Lot("shelf_tea", 5, -2)),
                out ShelfRig rig);

            Assert.AreEqual("2x3", rig.Lots());
            Assert.AreEqual(0, report.Refund);
            Assert.AreEqual(4, rig.Log.Warnings.Count);
        }

        // The limit of JsonUtility that ADR-0004 accepts: a cost that is not a number reads as 0.
        [Test]
        public void TryRestore_CostIsText_ReadsAsZero()
        {
            LoadReport report = Restore(
                Save("{\"shelf\":\"shelf_noodle\",\"good\":\"good_noodle\",\"count\":2,\"cost\":\"abc\"}"),
                out ShelfRig rig);

            Assert.AreEqual("2x0", rig.Lots());
            Assert.AreEqual(0, report.Refund);
        }

        [Test]
        public void TryRestore_HugeNumbers_PayNoMoreThanTheyCan()
        {
            LoadReport report = Restore(
                Save(Lot("shelf_tea", int.MaxValue, int.MaxValue), Lot(ShelfRig.Noodle, 1, int.MaxValue)),
                out ShelfRig rig);

            Assert.AreEqual(int.MaxValue, report.Refund);
            Assert.AreEqual("1x9999999", rig.Lots());
        }

        [Test]
        public void TryRestore_LotOfNothing_IsNoLot()
        {
            Restore(Save(Lot(ShelfRig.Noodle, 0, 7), Lot(ShelfRig.Noodle, 1, 3)), out ShelfRig rig);

            Assert.AreEqual("1x3", rig.Lots());
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("{\"v\":1,\"lo")]
        [TestCase("{\"v\":2,\"lots\":[]}")]
        [TestCase("{\"lots\":[]}")]
        public void TryRestore_DamagedSection_IsRefusedAndNothingChanges(string json)
        {
            var rig = new ShelfRig(isNewGame: true, isLoaded: false);

            Assert.IsFalse(rig.Shelves.TryRestore(json, new LoadReport()));

            Assert.AreEqual("on:3 held:0 free:9 Stocked", rig.State());
        }

        // AC-4

        [Test]
        public void SetDamaged_EveryShelf_IsEmpty()
        {
            var rig = new ShelfRig(isNewGame: true);

            rig.Shelves.SetDamaged();

            Assert.IsTrue(rig.Shelves.All.All(shelf => shelf.OnShelf == 0 && shelf.Level == StockLevel.Empty));
        }

        [Test]
        public void SaveService_ShelfThatIsGone_PaysItBackIntoTheWallet()
        {
            var rig = new ShelfRig(isLoaded: false);
            var save = new SaveRig(rig.Shelves);
            save.Storage.Files[SaveFile.Main] = save.FileText(
                SaveRig.Money(90), ("shelves", Save(Lot("shelf_tea", 3, 2), Lot(ShelfRig.Noodle, 4, 3))));

            save.Start();

            Assert.AreEqual(96, save.Wallet.Balance);
            Assert.AreEqual("4x3", rig.Lots());
        }

        // Goods of the older file with the money of the newer one would be goods for free.
        [Test]
        public void SaveService_ShelvesDamagedInTheMainFile_StaysEmptyAndLeavesTheBackup()
        {
            var rig = new ShelfRig(isLoaded: false);
            var save = new SaveRig(rig.Shelves);
            save.Storage.Files[SaveFile.Main] = save.FileText(SaveRig.Money(90), ("shelves", "{\"v\":1,\"lo"));
            save.Storage.Files[SaveFile.Backup] =
                save.FileText(SaveRig.Money(50), ("shelves", Save(Lot(ShelfRig.Noodle, 4, 3))));

            save.Start();

            Assert.AreEqual(90, save.Wallet.Balance);
            Assert.AreEqual("on:0 held:0 free:12 Empty", rig.State());
        }

        // What each shelf sells: design/gdd/unlocks.md

        // AC-UNL-15: a file of the MVP does not have the types.
        [Test]
        public void TryRestore_FileOfTheMvp_KeepsTheGoodsOfEveryShelf()
        {
            Restore(Save(Lot(ShelfRig.Noodle, 2, 3)), out ShelfRig rig);

            Assert.IsTrue(rig.Shelves.All.All(shelf => shelf.GoodId == shelf.Id.Replace("shelf_", "good_")));
            Assert.AreEqual("2x3", rig.Lots());
        }

        // AC-UNL-16: the first shelf keeps the goods, the other goes back to its own, and what stood on it is paid back.
        [Test]
        public void TryRestore_TwoShelvesWithOneKind_KeepsTheFirstAndPaysTheOther()
        {
            string json = "{\"v\":1,\"lots\":[" + Lot(ShelfRig.Noodle, 2, 3) + "," + Lot(ShelfRig.Soda, 4, 3)
                + "],\"types\":[{\"shelf\":\"shelf_noodle\",\"good\":\"good_noodle\"},"
                + "{\"shelf\":\"shelf_soda\",\"good\":\"good_noodle\"}]}";

            LoadReport report = Restore(json, out ShelfRig rig);

            Assert.AreEqual(12, report.Refund);
            Assert.AreEqual("2x3", rig.Lots());
            string[] goods = rig.Shelves.All.Select(shelf => shelf.GoodId).ToArray();
            CollectionAssert.AreEqual(goods.Distinct(), goods);
            Assert.AreEqual("good_soda", rig.Shelves.All.Single(shelf => shelf.Id == ShelfRig.Soda).GoodId);
        }

        // A shelf with a good saved kind keeps it, also when a shelf before it lost its own.
        [Test]
        public void TryRestore_FirstShelfLostItsKind_DoesNotTakeTheKindOfAnother()
        {
            string json = "{\"v\":1,\"lots\":[" + Lot(ShelfRig.Soda, 12, 3)
                + "],\"types\":[{\"shelf\":\"shelf_noodle\",\"good\":\"good_gone\"},"
                + "{\"shelf\":\"shelf_soda\",\"good\":\"good_noodle\"}]}";

            LoadReport report = Restore(json, out ShelfRig rig);

            Assert.AreEqual(0, report.Refund);
            ShelfInfo soda = rig.Shelves.All.Single(shelf => shelf.Id == ShelfRig.Soda);
            Assert.AreEqual("good_noodle", soda.GoodId);
            Assert.AreEqual(12, soda.OnShelf);
            string[] goods = rig.Shelves.All.Select(shelf => shelf.GoodId).ToArray();
            CollectionAssert.AreEqual(goods.Distinct(), goods);
        }

        private static LoadReport Restore(string json, out ShelfRig rig)
        {
            rig = new ShelfRig(isLoaded: false);
            var report = new LoadReport();
            Assert.IsTrue(rig.Shelves.TryRestore(json, report));
            return report;
        }

        private static string Save(params string[] lots) => "{\"v\":1,\"lots\":[" + string.Join(",", lots) + "]}";

        private static string Lot(string shelf, int count, int cost) =>
            $"{{\"shelf\":\"{shelf}\",\"good\":\"good_noodle\",\"count\":{count},\"cost\":{cost}}}";
    }
}
