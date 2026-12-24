using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Catalog
{
    /// <summary>AC-1 to AC-4 of item-catalog story 001.</summary>
    public class CatalogRulesTests
    {
        private static readonly GoodSource[] NoGoods = Array.Empty<GoodSource>();
        private static readonly DecorSource[] NoDecors = Array.Empty<DecorSource>();

        private List<DataProblem> _problems;

        [SetUp]
        public void SetUp() => _problems = new List<DataProblem>();

        // AC-1

        [TestCase(4, 4, 6, true)]
        [TestCase(4, 3, 6, true)]
        [TestCase(0, 5, 6, true)]
        [TestCase(-1, 5, 6, true)]
        [TestCase(3, 5, 0, true)]
        [TestCase(3, 5, 25, true)]
        [TestCase(3, 5, 6, false)]
        public void Build_GoodBreakingOneRule_DropsItWithOneError(int buy, int sell, int units, bool hasIcon)
        {
            GoodSource bad = CatalogSamples.Good("good_bad");
            bad.BuyPrice = buy;
            bad.SellPrice = sell;
            bad.UnitsPerBox = units;
            bad.HasIcon = hasIcon;

            ItemCatalog catalog = BuildGoods(CatalogSamples.Good("good_tea"), bad, CatalogSamples.Good("good_soda"));

            Assert.IsFalse(catalog.TryGetGood("good_bad", out _));
            Assert.IsTrue(catalog.TryGetGood("good_tea", out _));
            Assert.IsTrue(catalog.TryGetGood("good_soda", out _));
            AssertOnlyProblem(Severity.Error, "good_bad");
        }

        [Test]
        public void Build_GoodWithSellPriceZero_HasTwoErrors()
        {
            GoodSource bad = CatalogSamples.Good("good_bad");
            bad.SellPrice = 0;

            ItemCatalog catalog = BuildGoods(bad);

            Assert.IsFalse(catalog.TryGetGood("good_bad", out _));
            Assert.AreEqual(2, Errors().Count);
            Assert.IsTrue(Errors().All(p => p.Source == "good_bad"));
        }

        [TestCase(1)]
        [TestCase(24)]
        public void Build_GoodAtTheLimits_LoadsWithoutProblem(int units)
        {
            GoodSource good = CatalogSamples.Good("good_tea");
            good.BuyPrice = 1;
            good.SellPrice = 2;
            good.UnitsPerBox = units;

            ItemCatalog catalog = BuildGoods(good);

            Assert.IsTrue(catalog.TryGetGood("good_tea", out _));
            Assert.IsEmpty(_problems);
        }

        [Test]
        public void Build_BadDiscontinuedGood_IsStillDropped()
        {
            GoodSource bad = CatalogSamples.Good("good_bad");
            bad.Discontinued = true;
            bad.HasIcon = false;

            ItemCatalog catalog = BuildGoods(bad);

            Assert.IsFalse(catalog.TryGetGood("good_bad", out _));
            AssertOnlyProblem(Severity.Error, "good_bad");
        }

        [Test]
        public void Build_EveryGoodBad_ReturnsEmptyCatalog()
        {
            GoodSource first = CatalogSamples.Good("good_tea");
            first.HasIcon = false;
            GoodSource second = CatalogSamples.Good("good_soda");
            second.UnitsPerBox = 0;

            ItemCatalog catalog = BuildGoods(first, second);

            Assert.IsFalse(catalog.TryGetGood("good_tea", out _));
            Assert.IsFalse(catalog.TryGetGood("good_soda", out _));
            Assert.IsEmpty(catalog.GoodsOnSale);
            Assert.AreEqual(2, Errors().Count);
        }

        // AC-2

        [TestCase(0, 1, 1, true)]
        [TestCase(-1, 1, 1, true)]
        [TestCase(30, 0, 1, true)]
        [TestCase(30, 1, 0, true)]
        [TestCase(30, 0, 0, true)]
        [TestCase(30, 1, 1, false)]
        public void Build_DecorBreakingOneRule_DropsItWithOneError(int price, int width, int depth, bool hasIcon)
        {
            DecorSource bad = CatalogSamples.Decor("decor_bad");
            bad.BuyPrice = price;
            bad.Width = width;
            bad.Depth = depth;
            bad.HasIcon = hasIcon;

            ItemCatalog catalog =
                BuildDecors(CatalogSamples.Decor("decor_rug"), bad, CatalogSamples.Decor("decor_bench"));

            Assert.IsFalse(catalog.TryGetDecor("decor_bad", out _));
            Assert.IsTrue(catalog.TryGetDecor("decor_rug", out _));
            Assert.IsTrue(catalog.TryGetDecor("decor_bench", out _));
            AssertOnlyProblem(Severity.Error, "decor_bad");
        }

        [Test]
        public void Build_DecorAtTheLimits_LoadsWithoutProblem()
        {
            DecorSource decor = CatalogSamples.Decor("decor_rug");
            decor.BuyPrice = 1;

            ItemCatalog catalog = BuildDecors(decor);

            Assert.IsTrue(catalog.TryGetDecor("decor_rug", out _));
            Assert.IsEmpty(_problems);
        }

        // AC-3

        [Test]
        public void Build_TwoGoodsWithOneId_KeepsTheFirst()
        {
            GoodSource first = CatalogSamples.Good("good_noodle");
            GoodSource second = CatalogSamples.Good("good_noodle");
            second.SellPrice = 9;

            ItemCatalog catalog = BuildGoods(first, second);

            Assert.IsTrue(catalog.TryGetGood("good_noodle", out GoodDef kept));
            Assert.AreEqual(first.SellPrice, kept.SellPrice);
            AssertOnlyProblem(Severity.Error, "good_noodle");
            StringAssert.Contains("duplicate", _problems[0].Message);
            StringAssert.Contains("good at index 1", _problems[0].Message);
        }

        [Test]
        public void Build_TwoDecorsWithOneId_KeepsTheFirst()
        {
            DecorSource first = CatalogSamples.Decor("decor_rug");
            DecorSource second = CatalogSamples.Decor("decor_rug");
            second.BuyPrice = 99;

            ItemCatalog catalog = BuildDecors(first, second);

            Assert.IsTrue(catalog.TryGetDecor("decor_rug", out DecorDef kept));
            Assert.AreEqual(first.BuyPrice, kept.BuyPrice);
            AssertOnlyProblem(Severity.Error, "decor_rug");
            StringAssert.Contains("duplicate", _problems[0].Message);
            StringAssert.Contains("decor at index 1", _problems[0].Message);
        }

        [Test]
        public void Build_FirstOfTwoRejected_IdStaysUsed()
        {
            GoodSource first = CatalogSamples.Good("good_noodle");
            first.HasIcon = false;

            ItemCatalog catalog = BuildGoods(first, CatalogSamples.Good("good_noodle"));

            Assert.IsFalse(catalog.TryGetGood("good_noodle", out _));
            Assert.AreEqual(2, Errors().Count);
            Assert.IsTrue(Errors().All(p => p.Source == "good_noodle"));
            StringAssert.Contains("icon", Errors()[0].Message);
            StringAssert.Contains("duplicate", Errors()[1].Message);
        }

        [Test]
        public void Build_ThreeGoodsWithOneId_HasTwoDuplicateErrors()
        {
            BuildGoods(
                CatalogSamples.Good("good_noodle"),
                CatalogSamples.Good("good_noodle"),
                CatalogSamples.Good("good_noodle"));

            Assert.AreEqual(2, Errors().Count);
            Assert.IsTrue(Errors().All(p => p.Source == "good_noodle" && p.Message.Contains("duplicate")));
            StringAssert.Contains("good at index 1", Errors()[0].Message);
            StringAssert.Contains("good at index 2", Errors()[1].Message);
        }

        [TestCase("noodle")]
        [TestCase("xgood_noodle")]
        [TestCase("good_")]
        [TestCase("Good_noodle")]
        [TestCase("good_m\u00EC")]
        [TestCase("good-noodle")]
        [TestCase("good_noodle ")]
        [TestCase("good_noodle\n")]
        [TestCase("")]
        [TestCase("decor_rug")]
        public void Build_GoodWithBadId_DropsItWithOneError(string id)
        {
            ItemCatalog catalog = BuildGoods(CatalogSamples.Good("good_tea"), CatalogSamples.Good(id));

            Assert.IsFalse(catalog.TryGetGood(id, out _));
            Assert.IsTrue(catalog.TryGetGood("good_tea", out _));
            AssertOnlyProblem(Severity.Error, id);
            StringAssert.Contains("good at index 1", _problems[0].Message);
        }

        [TestCase("good_noodle")]
        [TestCase("xdecor_rug")]
        [TestCase("decor_")]
        [TestCase("decor_rug\n")]
        public void Build_DecorWithBadId_DropsItWithOneError(string id)
        {
            ItemCatalog catalog = BuildDecors(CatalogSamples.Decor(id));

            Assert.IsFalse(catalog.TryGetDecor(id, out _));
            AssertOnlyProblem(Severity.Error, id);
            StringAssert.Contains("decor at index 0", _problems[0].Message);
        }

        [Test]
        public void Build_GoodWithNullId_HasOneErrorWithEmptySource()
        {
            BuildGoods(CatalogSamples.Good(null));

            AssertOnlyProblem(Severity.Error, string.Empty);
            StringAssert.Contains("good at index 0", _problems[0].Message);
        }

        [Test]
        public void Build_TwoEmptyIds_HasNoDuplicateError()
        {
            BuildGoods(CatalogSamples.Good(string.Empty), CatalogSamples.Good(string.Empty));

            Assert.AreEqual(2, Errors().Count);
            Assert.IsFalse(Errors().Any(p => p.Message.Contains("duplicate")));
        }

        [Test]
        public void Build_GoodIdWithDigit_Loads()
        {
            ItemCatalog catalog = BuildGoods(CatalogSamples.Good("good_tea2"));

            Assert.IsTrue(catalog.TryGetGood("good_tea2", out _));
            Assert.IsEmpty(_problems);
        }

        [Test]
        public void Build_BadIdAndNoIcon_HasTwoErrorsWithPlace()
        {
            GoodSource bad = CatalogSamples.Good("noodle");
            bad.HasIcon = false;

            BuildGoods(bad);

            Assert.AreEqual(2, Errors().Count);
            Assert.IsTrue(Errors().All(p => p.Source == "noodle" && p.Message.Contains("good at index 0")));
        }

        [Test]
        public void Build_DuplicateWithNoIcon_HasTwoErrorsAndKeepsTheFirst()
        {
            GoodSource second = CatalogSamples.Good("good_noodle");
            second.HasIcon = false;

            ItemCatalog catalog = BuildGoods(CatalogSamples.Good("good_noodle"), second);

            Assert.IsTrue(catalog.TryGetGood("good_noodle", out _));
            Assert.AreEqual(2, Errors().Count);
            Assert.IsTrue(Errors().All(p => p.Source == "good_noodle" && p.Message.Contains("good at index 1")));
        }

        [Test]
        public void Build_BadIdWithWarnings_WarningsNameThePlace()
        {
            DecorSource bad = CatalogSamples.Decor("rug");
            bad.HasModel = false;
            bad.ShortName = new string('a', 11);

            BuildDecors(bad);

            Assert.AreEqual(1, Errors().Count);
            Assert.AreEqual(2, Warnings().Count);
            Assert.IsTrue(_problems.All(p => p.Source == "rug" && p.Message.Contains("decor at index 0")));
        }

        // AC-4

        [Test]
        public void Build_DecorWithoutModel_LoadsWithOneWarning()
        {
            DecorSource decor = CatalogSamples.Decor("decor_rug");
            decor.HasModel = false;

            ItemCatalog catalog = BuildDecors(decor);

            Assert.IsTrue(catalog.TryGetDecor("decor_rug", out _));
            AssertOnlyProblem(Severity.Warning, "decor_rug");
        }

        [Test]
        public void Build_GoodWithoutSound_LoadsWithOneWarning()
        {
            GoodSource good = CatalogSamples.Good("good_tea");
            good.HasSound = false;

            ItemCatalog catalog = BuildGoods(good);

            Assert.IsTrue(catalog.TryGetGood("good_tea", out _));
            AssertOnlyProblem(Severity.Warning, "good_tea");
        }

        [Test]
        public void Build_GoodNameOfElevenCharacters_LoadsWithOneWarning()
        {
            GoodSource good = CatalogSamples.Good("good_tea");
            good.ShortName = new string('a', 11);

            ItemCatalog catalog = BuildGoods(good);

            Assert.IsTrue(catalog.TryGetGood("good_tea", out _));
            AssertOnlyProblem(Severity.Warning, "good_tea");
        }

        [Test]
        public void Build_DecorNameOfElevenCharacters_LoadsWithOneWarning()
        {
            DecorSource decor = CatalogSamples.Decor("decor_rug");
            decor.ShortName = new string('a', 11);

            ItemCatalog catalog = BuildDecors(decor);

            Assert.IsTrue(catalog.TryGetDecor("decor_rug", out _));
            AssertOnlyProblem(Severity.Warning, "decor_rug");
        }

        [Test]
        public void Build_NameOfTenCharacters_HasNoWarning()
        {
            GoodSource good = CatalogSamples.Good("good_tea");
            good.ShortName = new string('a', 10);

            BuildGoods(good);

            Assert.IsEmpty(_problems);
        }

        [Test]
        public void Build_DecomposedNameOfTenCharacters_HasNoWarning()
        {
            GoodSource good = CatalogSamples.Good("good_tea");
            good.ShortName = new string('\u1EBF', 10).Normalize(NormalizationForm.FormD);
            Assert.Greater(good.ShortName.Length, 10, "The sample must be longer before NFC.");

            BuildGoods(good);

            Assert.IsEmpty(_problems);
        }

        [Test]
        public void Build_NoSoundAndLongName_HasTwoWarnings()
        {
            GoodSource good = CatalogSamples.Good("good_tea");
            good.HasSound = false;
            good.ShortName = new string('a', 11);

            ItemCatalog catalog = BuildGoods(good);

            Assert.IsTrue(catalog.TryGetGood("good_tea", out _));
            Assert.AreEqual(2, Warnings().Count);
            Assert.IsEmpty(Errors());
            Assert.IsTrue(Warnings().All(p => p.Source == "good_tea"));
        }

        [Test]
        public void Build_NoIconAndNoSound_DropsItWithErrorAndWarning()
        {
            GoodSource good = CatalogSamples.Good("good_tea");
            good.HasIcon = false;
            good.HasSound = false;

            ItemCatalog catalog = BuildGoods(good);

            Assert.IsFalse(catalog.TryGetGood("good_tea", out _));
            Assert.AreEqual(1, Errors().Count);
            Assert.AreEqual(1, Warnings().Count);
            Assert.IsTrue(_problems.All(p => p.Source == "good_tea"));
        }

        [Test]
        public void Build_NullName_LoadsAsEmptyWithoutWarning()
        {
            GoodSource good = CatalogSamples.Good("good_tea");
            good.ShortName = null;

            ItemCatalog catalog = BuildGoods(good);

            Assert.IsTrue(catalog.TryGetGood("good_tea", out GoodDef loaded));
            Assert.AreEqual(string.Empty, loaded.ShortName);
            Assert.IsEmpty(_problems);
        }

        [Test]
        public void Build_DecorNullName_LoadsAsEmptyWithoutWarning()
        {
            DecorSource decor = CatalogSamples.Decor("decor_rug");
            decor.ShortName = null;

            ItemCatalog catalog = BuildDecors(decor);

            Assert.IsTrue(catalog.TryGetDecor("decor_rug", out DecorDef loaded));
            Assert.AreEqual(string.Empty, loaded.ShortName);
            Assert.IsEmpty(_problems);
        }

        // The data of a loaded item

        [Test]
        public void Build_Good_CopiesEveryField()
        {
            ItemCatalog catalog = BuildGoods(new GoodSource
            {
                Id = "good_tea",
                ShortName = "Trà",
                BuyPrice = 2,
                SellPrice = 7,
                UnitsPerBox = 12,
                SortOrder = 4,
                Discontinued = true,
                HasIcon = true,
                HasSound = true,
            });

            Assert.IsTrue(catalog.TryGetGood("good_tea", out GoodDef loaded));
            Assert.AreEqual("good_tea", loaded.Id);
            Assert.AreEqual("Trà", loaded.ShortName);
            Assert.AreEqual(2, loaded.BuyPrice);
            Assert.AreEqual(7, loaded.SellPrice);
            Assert.AreEqual(12, loaded.UnitsPerBox);
            Assert.AreEqual(4, loaded.SortOrder);
            Assert.IsTrue(loaded.Discontinued);
        }

        // One field is true at a time, so that no two of the yes/no fields can be swapped unseen.
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(false, false, true)]
        public void Build_Decor_CopiesEveryField(bool canRotate, bool blocksPath, bool discontinued)
        {
            ItemCatalog catalog = BuildDecors(new DecorSource
            {
                Id = "decor_rug",
                ShortName = "Thảm",
                BuyPrice = 70,
                Width = 2,
                Depth = 3,
                CanRotate = canRotate,
                AllowedCells = PlaceableCells.Alley,
                Layer = DecorLayer.Standing,
                BlocksPath = blocksPath,
                SortOrder = 5,
                Discontinued = discontinued,
                HasIcon = true,
                HasModel = true,
            });

            Assert.IsTrue(catalog.TryGetDecor("decor_rug", out DecorDef loaded));
            Assert.AreEqual("decor_rug", loaded.Id);
            Assert.AreEqual("Thảm", loaded.ShortName);
            Assert.AreEqual(70, loaded.BuyPrice);
            Assert.AreEqual(2, loaded.Width);
            Assert.AreEqual(3, loaded.Depth);
            Assert.AreEqual(canRotate, loaded.CanRotate);
            Assert.AreEqual(PlaceableCells.Alley, loaded.AllowedCells);
            Assert.AreEqual(DecorLayer.Standing, loaded.Layer);
            Assert.AreEqual(blocksPath, loaded.BlocksPath);
            Assert.AreEqual(5, loaded.SortOrder);
            Assert.AreEqual(discontinued, loaded.Discontinued);
        }

        // Packs: design/gdd/unlocks.md

        [Test]
        public void Build_ItemsInAPack_KnowTheirPackAndTheOthersAreOpen()
        {
            ItemCatalog catalog = BuildWithPacks(NewPack("pack_a"));

            Assert.IsEmpty(_problems);
            Assert.IsTrue(catalog.TryGetGood("good_in", out GoodDef inside));
            Assert.AreEqual("pack_a", inside.PackId);
            Assert.IsTrue(catalog.TryGetGood("good_0", out GoodDef open));
            Assert.IsNull(open.PackId);
        }

        [TestCase("pack_A", 100, "Bộ")]
        [TestCase("coffee", 100, "Bộ")]
        [TestCase("pack_a", 49, "Bộ")]
        [TestCase("pack_a", 2001, "Bộ")]
        public void Build_BrokenPack_OneErrorAndItsItemIsOpen(string id, int price, string name)
        {
            ItemCatalog catalog = BuildWithPacks(new PackSource { Id = id, Price = price, ShortName = name });

            Assert.AreEqual(1, Errors().Count, string.Join("; ", _problems.Select(p => p.Message)));
            Assert.IsTrue(catalog.TryGetGood("good_in", out GoodDef inside));
            Assert.IsNull(inside.PackId);
        }

        [TestCase(50)]
        [TestCase(2000)]
        public void Build_PackPriceAtTheLimits_HasNoProblem(int price)
        {
            PackSource pack = NewPack("pack_a");
            pack.Price = price;

            BuildWithPacks(pack);

            Assert.IsEmpty(_problems);
        }

        [Test]
        public void Build_PackWithoutItems_OneError()
        {
            BuildWithPacks(NewPack("pack_a"), NewPack("pack_empty"));

            AssertOnlyProblem(Severity.Error, "pack_empty");
        }

        [Test]
        public void Build_ItemOfAPackThatIsNotListed_OneErrorAndTheItemIsOpen()
        {
            List<GoodSource> goods = OpenGoods(4);
            goods.Add(CatalogSamples.Good("good_in"));
            goods[4].PackId = "pack_lost";

            ItemCatalog catalog = CatalogRules.Build(goods, NoDecors, new PackSource[0], _problems);

            AssertOnlyProblem(Severity.Error, "good_in");
            Assert.IsTrue(catalog.TryGetGood("good_in", out GoodDef inside));
            Assert.IsNull(inside.PackId);
        }

        [TestCase(3, 1)]
        [TestCase(4, 0)]
        public void Build_OpenGoods_ErrorBelowFour(int open, int errorCount)
        {
            List<GoodSource> goods = OpenGoods(open);
            goods.Add(CatalogSamples.Good("good_in"));
            goods[open].PackId = "pack_a";

            CatalogRules.Build(goods, NoDecors, new[] { NewPack("pack_a") }, _problems);

            Assert.AreEqual(errorCount, Errors().Count);
        }

        // Four open goods earn 2 a unit. The best four with the new one earn (6 + profit) / 4: 1.25 times 2 is a profit of 4.
        [TestCase(4, 0)]
        [TestCase(5, 1)]
        public void CheckMargin_GoodOfAPack_WarnsWhenTheShopEarnsTooMuchMore(int profit, int warningCount)
        {
            List<GoodSource> goods = OpenGoods(4);
            goods.Add(CatalogSamples.Good("good_in"));
            goods[4].PackId = "pack_a";
            foreach (GoodSource good in goods) good.SellPrice = good.BuyPrice + 2;
            goods[4].SellPrice = goods[4].BuyPrice + profit;

            CatalogSafeRange.CheckMargin(goods, "catalog", _problems);

            Assert.AreEqual(warningCount, Warnings().Count);
        }

        private static PackSource NewPack(string id) => new PackSource { Id = id, ShortName = "Bộ", Price = 100 };

        private static List<GoodSource> OpenGoods(int count) =>
            Enumerable.Range(0, count).Select(i => CatalogSamples.Good("good_" + i)).ToList();

        // Four open goods and one in the first pack.
        private ItemCatalog BuildWithPacks(params PackSource[] packs)
        {
            List<GoodSource> goods = OpenGoods(4);
            goods.Add(CatalogSamples.Good("good_in"));
            goods[4].PackId = packs[0].Id;
            return CatalogRules.Build(goods, NoDecors, packs, _problems);
        }

        private ItemCatalog BuildGoods(params GoodSource[] goods) => CatalogRules.Build(goods, NoDecors, _problems);

        private ItemCatalog BuildDecors(params DecorSource[] decors) => CatalogRules.Build(NoGoods, decors, _problems);

        private List<DataProblem> Errors() => _problems.Where(p => p.Severity == Severity.Error).ToList();

        private List<DataProblem> Warnings() => _problems.Where(p => p.Severity == Severity.Warning).ToList();

        private void AssertOnlyProblem(Severity severity, string source)
        {
            Assert.AreEqual(1, _problems.Count, string.Join("; ", _problems.Select(p => p.Message)));
            Assert.AreEqual(severity, _problems[0].Severity);
            Assert.AreEqual(source, _problems[0].Source);
        }
    }
}
