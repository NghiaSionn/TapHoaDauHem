using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>ADR-0009: one owner per unit. Whatever the player does, no unit is lost or doubled.</summary>
    public class GoodsConservationTests
    {
        private const int Steps = 3000;

        // The lowest price above a buy price of 1.
        private const int CounterPrice = 2;

        private static readonly string[] Goods = { BoxRig.Noodle, BoxRig.Soda, BoxRig.Snack, BoxRig.Candy };

        // A fixed seed gives the same steps each time.
        [Test]
        public void AnySteps_WithSavingAndLoading_KeepEveryUnitAndEveryDong([Values(1, 2, 3, 4)] int seed)
        {
            var random = new Random(seed);
            var rig = new BoxRig(money: 2000, isNewGame: true);
            Dictionary<string, IItemCatalog> counters = Goods.ToDictionary(good => good, CounterOf);
            Dictionary<string, int> expected = Goods.ToDictionary(good => good, good => Count(rig, counters[good]));
            Assert.AreEqual(9, expected[BoxRig.Noodle], "Three on the shelf and the first box");
            var tickets = new List<Ticket>();
            int money = rig.Wallet.Balance, sold = 0, placed = 0, reloads = 0;

            for (int step = 0; step < Steps; step++)
            {
                string good = Goods[random.Next(Goods.Length)];
                switch (random.Next(12))
                {
                    case 0:
                    case 1:
                        if (rig.Ordering.TryOrder(good) != OrderResult.Ok) break;
                        rig.Catalog.TryGetGood(good, out GoodDef def);
                        expected[good] += def.UnitsPerBox;
                        money -= def.BoxCost;
                        placed++;
                        break;
                    case 2:
                    case 3:
                        rig.GoTo(BoxRig.BoxSpots[random.Next(6)]);
                        break;
                    case 4:
                    case 5:
                        rig.GoToShelf(good);
                        break;
                    case 6:
                        rig.GoTo(BoxRig.Away);
                        break;
                    case 7:
                        if (rig.Shelves.TryTake(BoxRig.ShelfOf(good), out Ticket ticket)) tickets.Add(ticket);
                        break;
                    case 8:
                        if (tickets.Count == 0) break;
                        if (random.Next(3) == 0)
                        {
                            Assert.IsTrue(rig.Shelves.PutBack(tickets[0]));
                        }
                        else
                        {
                            Assert.IsTrue(rig.Shelves.MarkSold(tickets[0]));
                            expected[tickets[0].GoodId]--;
                            sold++;
                        }

                        tickets.RemoveAt(0);
                        break;
                    case 9 when random.Next(10) == 0:
                        rig = rig.Reload();
                        tickets.Clear();
                        reloads++;
                        break;
                    default:
                        rig.Run(random.Next(1, 30) * BoxRig.Frame);
                        break;
                }

                foreach (string id in Goods)
                {
                    Assert.AreEqual(expected[id], Count(rig, counters[id]), $"{id} after step {step}");
                }

                Assert.AreEqual(money, rig.Wallet.Balance);
                Assert.LessOrEqual(rig.Ordering.UsedDoorSlots, 6);
                Assert.LessOrEqual(rig.Carry.Boxes.Count, 2);
            }

            // Otherwise the steps proved nothing.
            Assert.Greater(sold, 10);
            Assert.Greater(placed, 10);
            Assert.Greater(reloads, 5);
        }

        private static int Count(BoxRig rig, IItemCatalog counter)
        {
            var stock = new StockCount();
            foreach (IStockSource source in new IStockSource[] { rig.Shelves, rig.Ordering, rig.Carry })
            {
                source.AddStockTo(stock);
            }

            return (int)stock.ValueAt(counter) / CounterPrice;
        }

        // Knows only these goods, so the value of the stock tells the number of units.
        private static IItemCatalog CounterOf(string goodId)
        {
            GoodSource good = CatalogSamples.Good(goodId);
            (good.BuyPrice, good.SellPrice) = (1, CounterPrice);
            return CatalogRules.Build(new List<GoodSource> { good }, new List<DecorSource>(), new List<DataProblem>());
        }
    }
}
