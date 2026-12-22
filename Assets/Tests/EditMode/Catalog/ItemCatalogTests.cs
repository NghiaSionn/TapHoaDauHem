using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Catalog
{
    /// <summary>AC-1 to AC-4 of item-catalog story 002.</summary>
    public class ItemCatalogTests
    {
        // More than 16, and not in alphabetical order: an unstable sort can leave a shorter list untouched.
        private static readonly string[] TwentySuffixes =
        {
            "q", "w", "e", "r", "t", "y", "u", "i", "o", "p", "a", "s", "d", "f", "g", "h", "j", "k", "l", "z",
        };

        // AC-1

        [TestCase("good_noodle", false)]
        [TestCase("good_soda", true)]
        public void TryGetGood_KnownId_ReturnsThatGood(string id, bool discontinued)
        {
            ItemCatalog catalog = BuildLookupCatalog();

            bool isFound = catalog.TryGetGood(id, out GoodDef good);

            Assert.IsTrue(isFound);
            Assert.AreEqual(id, good.Id);
            Assert.AreEqual(discontinued, good.Discontinued);
        }

        [TestCase("decor_stool", false)]
        [TestCase("decor_rug", true)]
        public void TryGetDecor_KnownId_ReturnsThatDecor(string id, bool discontinued)
        {
            ItemCatalog catalog = BuildLookupCatalog();

            bool isFound = catalog.TryGetDecor(id, out DecorDef decor);

            Assert.IsTrue(isFound);
            Assert.AreEqual(id, decor.Id);
            Assert.AreEqual(discontinued, decor.Discontinued);
        }

        [TestCase("good_unknown")]
        [TestCase("")]
        [TestCase(null)]
        [TestCase("decor_stool")]
        [TestCase("GOOD_NOODLE")]
        public void TryGetGood_NoGoodWithThatId_ReturnsFalse(string id)
        {
            ItemCatalog catalog = BuildLookupCatalog();

            bool isFound = catalog.TryGetGood(id, out GoodDef good);

            Assert.IsFalse(isFound);
            Assert.IsNull(good);
        }

        [TestCase("decor_unknown")]
        [TestCase("")]
        [TestCase(null)]
        [TestCase("good_noodle")]
        [TestCase("DECOR_STOOL")]
        public void TryGetDecor_NoDecorWithThatId_ReturnsFalse(string id)
        {
            ItemCatalog catalog = BuildLookupCatalog();

            bool isFound = catalog.TryGetDecor(id, out DecorDef decor);

            Assert.IsFalse(isFound);
            Assert.IsNull(decor);
        }

        // AC-2

        [Test]
        public void GoodsOnSale_MixedSortOrders_SortedWithoutDiscontinued()
        {
            ItemCatalog catalog = Build(new[]
            {
                Good("good_d", 3), Good("good_c", 1), Good("good_b", 2, true), Good("good_a", 1),
            });

            CollectionAssert.AreEqual(new[] { "good_c", "good_a", "good_d" }, Ids(catalog.GoodsOnSale));
        }

        [Test]
        public void DecorOnSale_MixedSortOrders_SortedWithoutDiscontinued()
        {
            ItemCatalog catalog = Build(decors: new[]
            {
                Decor("decor_d", 3), Decor("decor_c", 1), Decor("decor_b", 2, true), Decor("decor_a", 1),
            });

            CollectionAssert.AreEqual(new[] { "decor_c", "decor_a", "decor_d" }, Ids(catalog.DecorOnSale));
        }

        [Test]
        public void GoodsOnSale_NegativeSortOrder_ComesBeforeZero()
        {
            ItemCatalog catalog = Build(new[] { Good("good_zero", 0), Good("good_minus", -1) });

            CollectionAssert.AreEqual(new[] { "good_minus", "good_zero" }, Ids(catalog.GoodsOnSale));
        }

        [Test]
        public void DecorOnSale_NegativeSortOrder_ComesBeforeZero()
        {
            ItemCatalog catalog = Build(decors: new[] { Decor("decor_zero", 0), Decor("decor_minus", -1) });

            CollectionAssert.AreEqual(new[] { "decor_minus", "decor_zero" }, Ids(catalog.DecorOnSale));
        }

        [Test]
        public void GoodsOnSale_EveryGoodDiscontinued_IsEmptyNotNull()
        {
            ItemCatalog catalog = Build(new[] { Good("good_tea", 1, true), Good("good_soda", 2, true) });

            Assert.IsNotNull(catalog.GoodsOnSale);
            Assert.IsEmpty(catalog.GoodsOnSale);
        }

        [Test]
        public void DecorOnSale_EveryDecorDiscontinued_IsEmptyNotNull()
        {
            ItemCatalog catalog = Build(decors: new[] { Decor("decor_rug", 1, true), Decor("decor_stool", 2, true) });

            Assert.IsNotNull(catalog.DecorOnSale);
            Assert.IsEmpty(catalog.DecorOnSale);
        }

        [Test]
        public void GoodsOnSale_TwentyWithOneSortOrder_KeepCatalogOrder()
        {
            string[] ids = TwentySuffixes.Select(suffix => "good_" + suffix).ToArray();

            ItemCatalog catalog = Build(ids.Select(id => Good(id, 1)).ToArray());

            CollectionAssert.AreEqual(ids, Ids(catalog.GoodsOnSale));
        }

        [Test]
        public void DecorOnSale_TwentyWithOneSortOrder_KeepCatalogOrder()
        {
            string[] ids = TwentySuffixes.Select(suffix => "decor_" + suffix).ToArray();

            ItemCatalog catalog = Build(decors: ids.Select(id => Decor(id, 1)).ToArray());

            CollectionAssert.AreEqual(ids, Ids(catalog.DecorOnSale));
        }

        // AC-3: the four goods of the MVP, then the two limits.

        [TestCase(3, 5, 6, 18, 12, TestName = "BoxCostAndProfit_Noodle_Are18And12")]
        [TestCase(6, 10, 6, 36, 24, TestName = "BoxCostAndProfit_Soda_Are36And24")]
        [TestCase(4, 6, 6, 24, 12, TestName = "BoxCostAndProfit_Snack_Are24And12")]
        [TestCase(1, 2, 12, 12, 12, TestName = "BoxCostAndProfit_Candy_Are12And12")]
        [TestCase(1, 2, 1, 1, 1, TestName = "BoxCostAndProfit_SmallestBox_Are1And1")]
        [TestCase(50, 150, 24, 1200, 2400, TestName = "BoxCostAndProfit_LargeBox_Are1200And2400")]
        public void BoxCostAndProfit_PricesAndUnits_FollowTheFormulas(
            int buy, int sell, int units, int boxCost, int boxProfit)
        {
            GoodSource source = CatalogSamples.Good("good_tea");
            source.BuyPrice = buy;
            source.SellPrice = sell;
            source.UnitsPerBox = units;

            ItemCatalog catalog = Build(new[] { source });

            Assert.IsTrue(catalog.TryGetGood("good_tea", out GoodDef good));
            Assert.AreEqual(boxCost, good.BoxCost);
            Assert.AreEqual(boxProfit, good.BoxProfit);
        }

        // AC-4

        [TestCase(typeof(GoodDef))]
        [TestCase(typeof(DecorDef))]
        [TestCase(typeof(ItemCatalog))]
        public void PublicMembers_CatalogType_CannotBeWritten(Type type)
        {
            const BindingFlags AllPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

            PropertyInfo[] properties = type.GetProperties(AllPublic);
            FieldInfo[] fields = type.GetFields(AllPublic);

            Assert.IsNotEmpty(properties, "Reflection found no property, so this test checks nothing.");
            Assert.IsEmpty(properties.Where(p => p.GetSetMethod() != null).Select(p => p.Name));
            Assert.IsEmpty(fields.Where(f => !f.IsInitOnly && !f.IsLiteral).Select(f => f.Name));
        }

        [Test]
        public void GoodsOnSale_ChangedThroughIList_Throws()
        {
            ItemCatalog catalog = Build(new[] { Good("good_tea", 1) });
            var list = (IList<GoodDef>)catalog.GoodsOnSale;
            GoodDef good = list[0];

            Assert.Throws<NotSupportedException>(() => list.Add(good));
            Assert.Throws<NotSupportedException>(() => list.RemoveAt(0));
            Assert.Throws<NotSupportedException>(() => list[0] = good);
        }

        [Test]
        public void DecorOnSale_ChangedThroughIList_Throws()
        {
            ItemCatalog catalog = Build(decors: new[] { Decor("decor_rug", 1) });
            var list = (IList<DecorDef>)catalog.DecorOnSale;
            DecorDef decor = list[0];

            Assert.Throws<NotSupportedException>(() => list.Add(decor));
            Assert.Throws<NotSupportedException>(() => list.RemoveAt(0));
            Assert.Throws<NotSupportedException>(() => list[0] = decor);
        }

        [Test]
        public void Build_RawDataChangedAfterwards_CatalogStaysTheSame()
        {
            var goods = new List<GoodSource> { CatalogSamples.Good("good_tea"), CatalogSamples.Good("good_soda") };
            var decors =
                new List<DecorSource> { CatalogSamples.Decor("decor_rug"), CatalogSamples.Decor("decor_stool") };
            int goodPrice = goods[0].BuyPrice;
            int sellPrice = goods[0].SellPrice;
            int decorPrice = decors[0].BuyPrice;
            ItemCatalog catalog = CatalogRules.Build(goods, decors, new List<DataProblem>());

            goods[0].BuyPrice = goodPrice + 1;
            goods[0].SellPrice = sellPrice + 1;
            decors[0].BuyPrice = decorPrice + 1;
            goods.RemoveAt(1);
            decors.RemoveAt(1);

            Assert.IsTrue(catalog.TryGetGood("good_tea", out GoodDef good));
            Assert.AreEqual(goodPrice, good.BuyPrice);
            Assert.AreEqual(sellPrice, good.SellPrice);
            Assert.IsTrue(catalog.TryGetDecor("decor_rug", out DecorDef decor));
            Assert.AreEqual(decorPrice, decor.BuyPrice);
            Assert.AreEqual(2, catalog.GoodsOnSale.Count);
            Assert.AreEqual(2, catalog.DecorOnSale.Count);
            Assert.IsTrue(catalog.TryGetGood("good_soda", out _));
            Assert.IsTrue(catalog.TryGetDecor("decor_stool", out _));
        }

        // One item on sale and one discontinued item of each kind.
        private static ItemCatalog BuildLookupCatalog() => Build(
            new[] { Good("good_noodle", 1), Good("good_soda", 2, true) },
            new[] { Decor("decor_stool", 1), Decor("decor_rug", 2, true) });

        private static ItemCatalog Build(GoodSource[] goods = null, DecorSource[] decors = null) => CatalogRules.Build(
            goods ?? Array.Empty<GoodSource>(), decors ?? Array.Empty<DecorSource>(), new List<DataProblem>());

        private static GoodSource Good(string id, int sortOrder, bool discontinued = false)
        {
            GoodSource good = CatalogSamples.Good(id);
            good.SortOrder = sortOrder;
            good.Discontinued = discontinued;
            return good;
        }

        private static DecorSource Decor(string id, int sortOrder, bool discontinued = false)
        {
            DecorSource decor = CatalogSamples.Decor(id);
            decor.SortOrder = sortOrder;
            decor.Discontinued = discontinued;
            return decor;
        }

        private static IEnumerable<string> Ids(IEnumerable<GoodDef> goods) => goods.Select(good => good.Id);

        private static IEnumerable<string> Ids(IEnumerable<DecorDef> decors) => decors.Select(decor => decor.Id);
    }
}
