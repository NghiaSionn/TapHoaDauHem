using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.EditMode.Catalog
{
    /// <summary>AC-1 to AC-4 of item-catalog story 003.</summary>
    public class CatalogAssetTests
    {
        private const string SearchFolder = "Assets/TapHoa";
        private const string DataFolder = "Assets/TapHoa/Data/";

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        // AC-1

        [Test]
        public void ToSource_Good_CopiesEveryNumberAndText()
        {
            GoodAsset asset = NewGood("good_tea");

            GoodSource source = asset.ToSource();

            Assert.AreEqual("good_tea", source.Id);
            Assert.AreEqual("Trà đá", source.ShortName);
            Assert.AreEqual(7, source.BuyPrice);
            Assert.AreEqual(11, source.SellPrice);
            Assert.AreEqual(13, source.UnitsPerBox);
            Assert.AreEqual(17, source.SortOrder);
        }

        [Test]
        public void ToSource_Decor_CopiesEveryNumberAndText()
        {
            DecorAsset asset = NewDecor("decor_table");

            DecorSource source = asset.ToSource();

            Assert.AreEqual("decor_table", source.Id);
            Assert.AreEqual("Bàn gỗ", source.ShortName);
            Assert.AreEqual(23, source.BuyPrice);
            Assert.AreEqual(3, source.Width);
            Assert.AreEqual(4, source.Depth);
            Assert.AreEqual(29, source.SortOrder);
        }

        [Test]
        public void ToSource_AssetNameDiffersFromId_UsesTheIdField()
        {
            GoodAsset good = NewGood("good_tea");
            DecorAsset decor = NewDecor("decor_table");
            good.name = "good_other";
            decor.name = "decor_other";

            Assert.AreEqual("good_tea", good.ToSource().Id);
            Assert.AreEqual("decor_table", decor.ToSource().Id);
        }

        [Test]
        public void ToSource_GoodDiscontinuedFlipped_ChangesOnlyThatField()
        {
            GoodAsset asset = NewGood("good_tea");
            GoodSource before = asset.ToSource();

            Set(asset, "_discontinued", p => p.boolValue = true);

            Assert.IsFalse(before.Discontinued);
            Assert.IsTrue(asset.ToSource().Discontinued);
            CollectionAssert.AreEqual(new[] { "Discontinued" }, ChangedProperties(before, asset.ToSource()));
        }

        [TestCase("_canRotate", "CanRotate")]
        [TestCase("_blocksPath", "BlocksPath")]
        [TestCase("_discontinued", "Discontinued")]
        public void ToSource_DecorBoolFlipped_ChangesOnlyThatField(string field, string property)
        {
            DecorAsset asset = NewDecor("decor_table");
            DecorSource before = asset.ToSource();

            Set(asset, field, p => p.boolValue = !p.boolValue);

            CollectionAssert.AreEqual(new[] { property }, ChangedProperties(before, asset.ToSource()));
        }

        [TestCase(PlaceableCells.None)]
        [TestCase(PlaceableCells.Floor)]
        [TestCase(PlaceableCells.Alley)]
        public void ToSource_DecorAllowedCellsChanged_ChangesOnlyThatField(PlaceableCells cells)
        {
            DecorAsset asset = NewDecor("decor_table");
            DecorSource before = asset.ToSource();

            Set(asset, "_allowedCells", p => p.intValue = (int)cells);

            Assert.AreEqual(cells, asset.ToSource().AllowedCells);
            CollectionAssert.AreEqual(new[] { "AllowedCells" }, ChangedProperties(before, asset.ToSource()));
        }

        [Test]
        public void ToSource_DecorLayerChanged_ChangesOnlyThatField()
        {
            DecorAsset asset = NewDecor("decor_table");
            DecorSource before = asset.ToSource();

            Set(asset, "_layer", p => p.intValue = (int)DecorLayer.Floor);

            Assert.AreEqual(DecorLayer.Standing, before.Layer);
            Assert.AreEqual(DecorLayer.Floor, asset.ToSource().Layer);
            CollectionAssert.AreEqual(new[] { "Layer" }, ChangedProperties(before, asset.ToSource()));
        }

        [TestCase("_icon", "HasIcon")]
        [TestCase("_soundMaterial", "HasSound")]
        public void ToSource_GoodReferenceRemoved_ClearsOnlyItsFlag(string field, string property)
        {
            GoodAsset asset = NewGood("good_tea");
            GoodSource before = asset.ToSource();

            Clear(asset, field);

            Assert.IsTrue(before.HasIcon && before.HasSound);
            CollectionAssert.AreEqual(new[] { property }, ChangedProperties(before, asset.ToSource()));
        }

        [TestCase("_icon", "HasIcon")]
        [TestCase("_model", "HasModel")]
        public void ToSource_DecorReferenceRemoved_ClearsOnlyItsFlag(string field, string property)
        {
            DecorAsset asset = NewDecor("decor_table");
            DecorSource before = asset.ToSource();

            Clear(asset, field);

            Assert.IsTrue(before.HasIcon && before.HasModel);
            CollectionAssert.AreEqual(new[] { property }, ChangedProperties(before, asset.ToSource()));
        }

        [Test]
        public void ReadSources_ThreeItems_KeepsTheirOrder()
        {
            ItemCatalogAsset catalog = NewCatalog(
                new[] { NewGood("good_c"), NewGood("good_a"), NewGood("good_b") },
                new[] { NewDecor("decor_c"), NewDecor("decor_a"), NewDecor("decor_b") });

            Read(catalog, out var goods, out var decors, out var emptySlots);

            CollectionAssert.AreEqual(new[] { "good_c", "good_a", "good_b" }, goods.Select(g => g.Id));
            CollectionAssert.AreEqual(new[] { "decor_c", "decor_a", "decor_b" }, decors.Select(d => d.Id));
            Assert.IsEmpty(emptySlots);
        }

        [Test]
        public void ReadSources_EmptySlots_SkipsAndReportsListAndIndex()
        {
            ItemCatalogAsset catalog = NewCatalog(
                new[] { NewGood("good_a"), null, NewGood("good_b"), null },
                new[] { NewDecor("decor_a"), null, NewDecor("decor_b"), null });

            Read(catalog, out var goods, out var decors, out var emptySlots);

            CollectionAssert.AreEqual(new[] { "good_a", "good_b" }, goods.Select(g => g.Id));
            CollectionAssert.AreEqual(new[] { "decor_a", "decor_b" }, decors.Select(d => d.Id));
            CollectionAssert.AreEqual(
                new[]
                {
                    (ItemCatalogAsset.GoodsListName, 1),
                    (ItemCatalogAsset.GoodsListName, 3),
                    (ItemCatalogAsset.DecorListName, 1),
                    (ItemCatalogAsset.DecorListName, 3),
                },
                emptySlots);
            Assert.DoesNotThrow(() => CatalogRules.Build(goods, decors, new List<DataProblem>()));
        }

        [Test]
        public void ReadSources_ListsAlreadyHaveItems_KeepsThem()
        {
            ItemCatalogAsset catalog = NewCatalog(
                new[] { NewGood("good_a"), null }, new[] { NewDecor("decor_a"), null });
            var goods = new List<GoodSource> { new GoodSource { Id = "good_old" } };
            var decors = new List<DecorSource> { new DecorSource { Id = "decor_old" } };
            var emptySlots = new List<(string ListName, int Index)> { ("Old", 7) };

            catalog.ReadSources(goods, decors, emptySlots);

            CollectionAssert.AreEqual(new[] { "good_old", "good_a" }, goods.Select(g => g.Id));
            CollectionAssert.AreEqual(new[] { "decor_old", "decor_a" }, decors.Select(d => d.Id));
            CollectionAssert.AreEqual(
                new[] { ("Old", 7), (ItemCatalogAsset.GoodsListName, 1), (ItemCatalogAsset.DecorListName, 1) },
                emptySlots);
        }

        // AC-2

        [Test]
        public void GoodAssets_Project_MatchTheGddTable()
        {
            GoodAsset[] assets = FindAssets<GoodAsset>().OrderBy(a => a.ToSource().SortOrder).ToArray();
            var expected = new[]
            {
                new ExpectedGood("good_noodle", "Mì gói", 3, 5, 6, 0xFFD23F, TapePattern.Plain, SoundMaterial.Wrapper),
                new ExpectedGood("good_soda", "Nước ngọt", 6, 10, 6, 0xE8433A, TapePattern.Plain, SoundMaterial.Can),
                new ExpectedGood("good_snack", "Snack", 4, 6, 6, 0x3D86D9, TapePattern.Plain, SoundMaterial.SnackBag),
                new ExpectedGood("good_candy", "Kẹo", 1, 2, 12, 0xFF8FC8, TapePattern.Dots, SoundMaterial.Candy),
                new ExpectedGood("good_coffee", "Cà phê", 4, 6, 6, 0x5B3A29, TapePattern.Plain, SoundMaterial.Wrapper, "pack_coffee"),
                new ExpectedGood("good_fish_sauce", "Nước mắm", 8, 11, 6, 0x1F8F8A, TapePattern.Stripes, SoundMaterial.Can, "pack_old_alley"),
                new ExpectedGood("good_melon_seed", "Hạt dưa", 5, 7, 6, 0xF7F1E3, TapePattern.Dots, SoundMaterial.Candy, "pack_tet"),
                new ExpectedGood("good_bread", "Bánh mì", 5, 7, 6, 0x82521B, TapePattern.Stripes, SoundMaterial.Wrapper, "pack_breakfast"),
                new ExpectedGood("good_tea", "Trà khô", 7, 9, 6, 0x2E392C, TapePattern.Stripes, SoundMaterial.Can, "pack_iced_tea"),
                new ExpectedGood("good_notebook", "Tập vở", 5, 7, 6, 0x865ED4, TapePattern.Stripes, SoundMaterial.Wrapper, "pack_school"),
                new ExpectedGood("good_ice_cream", "Cà rem", 4, 6, 6, 0xCBE7E7, TapePattern.Stripes, SoundMaterial.SnackBag, "pack_ice_cream"),
                new ExpectedGood("good_egg", "Trứng vịt", 2, 3, 12, 0xD4FBFF, TapePattern.Plain, SoundMaterial.Wrapper, "pack_kitchen"),
                new ExpectedGood("good_detergent", "Bột giặt", 9, 11, 6, 0x192256, TapePattern.Plain, SoundMaterial.SnackBag, "pack_laundry"),
                new ExpectedGood("good_rice", "Gạo", 10, 12, 6, 0x94928E, TapePattern.Plain, SoundMaterial.Wrapper, "pack_orchard"),
                new ExpectedGood("good_sandal", "Dép tổ ong", 11, 13, 6, 0x928B0E, TapePattern.Dots, SoundMaterial.Wrapper, "pack_pets"),
                new ExpectedGood("good_peanut", "Đậu phộng", 3, 4, 12, 0x72B170, TapePattern.Dots, SoundMaterial.Candy, "pack_karaoke"),
                new ExpectedGood("good_mooncake", "Bánh nướng", 12, 14, 6, 0xFF9219, TapePattern.Stripes, SoundMaterial.Wrapper, "pack_mid_autumn"),
                new ExpectedGood("good_dried_squid", "Khô mực", 14, 16, 6, 0xD5A779, TapePattern.Stripes, SoundMaterial.SnackBag, "pack_seaside"),
                new ExpectedGood("good_scarf", "Khăn rằn", 10, 12, 6, 0x302E3E, TapePattern.Dots, SoundMaterial.Wrapper, "pack_delta"),
                new ExpectedGood("good_top", "Con quay", 2, 3, 12, 0x68200A, TapePattern.Dots, SoundMaterial.Candy, "pack_toys"),
                new ExpectedGood("good_mango", "Xoài cát", 7, 9, 6, 0xB9FF8B, TapePattern.Dots, SoundMaterial.Wrapper, "pack_market"),
                new ExpectedGood("good_greens", "Rau muống", 2, 3, 12, 0x74E88B, TapePattern.Plain, SoundMaterial.SnackBag, "pack_market"),
                new ExpectedGood("good_canned_fish", "Cá hộp", 8, 10, 6, 0xB92E8B, TapePattern.Dots, SoundMaterial.Can, "pack_handy"),
                new ExpectedGood("good_phone_card", "Thẻ cào", 10, 12, 6, 0x005DD1, TapePattern.Dots, SoundMaterial.Wrapper, "pack_handy"),
            };

            Assert.AreEqual(expected.Length, assets.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                ExpectedGood row = expected[i];
                GoodSource source = assets[i].ToSource();

                Assert.AreEqual(row.Id, source.Id);
                Assert.AreEqual(row.Id, FileName(assets[i]));
                AssertName(row.Name, source.ShortName);
                Assert.AreEqual(row.Buy, source.BuyPrice, row.Id);
                Assert.AreEqual(row.Sell, source.SellPrice, row.Id);
                Assert.AreEqual(row.Units, source.UnitsPerBox, row.Id);
                Assert.AreEqual(row.Color, (Color32)assets[i].TapeColor, row.Id);
                Assert.AreEqual(row.Pattern, assets[i].TapePattern, row.Id);
                Assert.AreEqual(row.Sound, assets[i].SoundMaterial, row.Id);
                Assert.AreEqual(row.Pack, source.PackId ?? string.Empty, row.Id);
                Assert.AreEqual(i + 1, source.SortOrder, row.Id);
                Assert.IsFalse(source.Discontinued, row.Id);
            }
        }

        [Test]
        public void DecorAssets_Project_MatchTheGddTable()
        {
            // The toys of the gift machine have their own table below.
            DecorAsset[] assets = FindAssets<DecorAsset>().Where(a => a.ToSource().Rarity == DecorRarity.None)
                .OrderBy(a => a.ToSource().SortOrder).ToArray();
            var expected = new[]
            {
                new ExpectedDecor("decor_shelf", "Kệ rời", 500, 2, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_basket_stack", "Rổ nhựa", 600, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_qr_sign", "Mã quét", 800, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_plant_pot", "Chậu cây", 80, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_plastic_stool", "Ghế nhựa", 60, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_stand_fan", "Quạt đứng", 120, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_rug", "Thảm", 70, 2, 2, DecorLayer.Floor),
                new ExpectedDecor("decor_lantern", "Đèn lồng", 150, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_trash_bin", "Thùng rác", 80, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_dog", "Chó mực", 320, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_mirror", "Gương cầu", 240, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_wind_chime", "Chuông gió", 180, 1, 1, DecorLayer.Standing),
                new ExpectedDecor("decor_plastic_table", "Bàn nhựa", 130, 1, 1, DecorLayer.Standing, "pack_coffee"),
                new ExpectedDecor("decor_deck_chair", "Ghế bố", 160, 1, 2, DecorLayer.Standing, "pack_coffee"),
                new ExpectedDecor("decor_radio", "Radio", 140, 1, 1, DecorLayer.Standing, "pack_old_alley"),
                new ExpectedDecor("decor_bicycle", "Xe đạp", 260, 1, 2, DecorLayer.Standing, "pack_old_alley"),
                new ExpectedDecor("decor_fruit_tray", "Mâm quả", 160, 1, 1, DecorLayer.Standing, "pack_tet"),
                new ExpectedDecor("decor_apricot_tree", "Cây mai", 300, 1, 1, DecorLayer.Standing, "pack_tet"),
                new ExpectedDecor("decor_bread_cart", "Tủ bánh mì", 320, 1, 1, DecorLayer.Standing, "pack_breakfast"),
                new ExpectedDecor("decor_coal_stove", "Bếp than", 180, 1, 1, DecorLayer.Standing, "pack_breakfast"),
                new ExpectedDecor("decor_tea_cooler", "Thùng trà", 190, 1, 1, DecorLayer.Standing, "pack_iced_tea"),
                new ExpectedDecor("decor_chess_table", "Bàn cờ", 220, 1, 1, DecorLayer.Standing, "pack_iced_tea"),
                new ExpectedDecor("decor_school_desk", "Bàn học", 240, 1, 1, DecorLayer.Standing, "pack_school"),
                new ExpectedDecor("decor_globe", "Địa cầu", 200, 1, 1, DecorLayer.Standing, "pack_school"),
                new ExpectedDecor("decor_ice_box", "Thùng kem", 300, 1, 1, DecorLayer.Standing, "pack_ice_cream"),
                new ExpectedDecor("decor_parasol", "Cây dù", 260, 1, 1, DecorLayer.Standing, "pack_ice_cream"),
                new ExpectedDecor("decor_cupboard", "Chạn bát", 340, 1, 1, DecorLayer.Standing, "pack_kitchen"),
                new ExpectedDecor("decor_rice_cooker", "Nồi cơm", 210, 1, 1, DecorLayer.Standing, "pack_kitchen"),
                new ExpectedDecor("decor_wash_basin", "Thau đồ", 190, 1, 1, DecorLayer.Standing, "pack_laundry"),
                new ExpectedDecor("decor_clothes_rack", "Giá phơi", 230, 1, 1, DecorLayer.Standing, "pack_laundry"),
                new ExpectedDecor("decor_water_jar", "Lu nước", 280, 1, 1, DecorLayer.Standing, "pack_orchard"),
                new ExpectedDecor("decor_carry_pole", "Quang gánh", 320, 1, 2, DecorLayer.Standing, "pack_orchard"),
                new ExpectedDecor("decor_fish_tank", "Hồ cá", 420, 1, 1, DecorLayer.Standing, "pack_pets"),
                new ExpectedDecor("decor_bird_cage", "Lồng chim", 300, 1, 1, DecorLayer.Standing, "pack_pets"),
                new ExpectedDecor("decor_speaker", "Loa kéo", 450, 1, 1, DecorLayer.Standing, "pack_karaoke"),
                new ExpectedDecor("decor_old_tv", "Tivi cũ", 400, 1, 1, DecorLayer.Standing, "pack_karaoke"),
                new ExpectedDecor("decor_star_lantern", "Đèn sao", 380, 1, 1, DecorLayer.Standing, "pack_mid_autumn"),
                new ExpectedDecor("decor_lion_head", "Đầu lân", 480, 1, 1, DecorLayer.Standing, "pack_mid_autumn"),
                new ExpectedDecor("decor_coracle", "Thúng chai", 600, 2, 2, DecorLayer.Standing, "pack_seaside"),
                new ExpectedDecor("decor_swim_ring", "Phao bơi", 260, 1, 1, DecorLayer.Standing, "pack_seaside"),
                new ExpectedDecor("decor_sampan", "Xuồng gỗ", 650, 1, 2, DecorLayer.Standing, "pack_delta"),
                new ExpectedDecor("decor_banana_tree", "Bụi chuối", 420, 1, 1, DecorLayer.Standing, "pack_delta"),
                new ExpectedDecor("decor_kiddie_ride", "Thú nhún", 700, 1, 1, DecorLayer.Standing, "pack_toys"),
                new ExpectedDecor("decor_claw_machine", "Gắp thú", 900, 1, 1, DecorLayer.Standing, "pack_toys"),
            };

            Assert.AreEqual(expected.Length, assets.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                ExpectedDecor row = expected[i];
                DecorSource source = assets[i].ToSource();

                Assert.AreEqual(row.Id, source.Id);
                Assert.AreEqual(row.Id, FileName(assets[i]));
                AssertName(row.Name, source.ShortName);
                Assert.AreEqual(row.Buy, source.BuyPrice, row.Id);
                Assert.AreEqual(row.Width, source.Width, row.Id);
                Assert.AreEqual(row.Depth, source.Depth, row.Id);
                Assert.AreEqual(row.Pack, source.PackId ?? string.Empty, row.Id);

                // A shelf faces the street and stays inside: design/gdd/extra-shelves.md, rule 2.
                Assert.AreEqual(row.Id == "decor_shelf", source.IsShelf, row.Id);
                Assert.AreEqual(!source.IsShelf, source.CanRotate, row.Id);
                Assert.AreEqual(row.Layer, source.Layer, row.Id);
                Assert.AreEqual(
                    source.IsShelf ? PlaceableCells.Floor : PlaceableCells.Floor | PlaceableCells.Alley,
                    source.AllowedCells, row.Id);

                // One walks on a rug, and around everything else: design/gdd/clear-paths.md.
                Assert.AreEqual(source.Layer == DecorLayer.Standing, source.BlocksPath, row.Id);
                Assert.AreEqual(i, source.SortOrder, row.Id);
                Assert.IsFalse(source.Discontinued, row.Id);
            }
        }

        // design/gdd/unlocks.md, the table of packs.
        [Test]
        public void PackAssets_Project_MatchTheGddTable()
        {
            PackSource[] packs = FindAssets<PackAsset>().Select(a => a.ToSource()).OrderBy(p => p.SortOrder).ToArray();

            var expected = new[]
            {
                ("pack_coffee", "Cà phê cóc", 150),
                ("pack_pallet", "Thùng mì", 200),
                ("pack_old_alley", "Hẻm xưa", 250),
                ("pack_ice_box", "Tủ mát", 250),
                ("pack_hanging", "Giá treo", 350),
                ("pack_market", "Hàng chợ", 400),
                ("pack_tet", "Tết", 400),
                ("pack_breakfast", "Ăn sáng", 450),
                ("pack_candy_jar", "Hũ kẹo", 450),
                ("pack_iced_tea", "Trà đá", 500),
                ("pack_bakery", "Tủ bánh", 500),
                ("pack_school", "Đi học", 550),
                ("pack_pantry", "Kệ gia vị", 550),
                ("pack_ice_cream", "Tủ kem", 600),
                ("pack_freezer", "Tủ đông", 600),
                ("pack_carousel", "Giá xoay", 650),
                ("pack_market_stall", "Sạp rau", 700),
                ("pack_kitchen", "Góc bếp", 700),
                ("pack_rice_stall", "Sạp gạo", 750),
                ("pack_laundry", "Giặt giũ", 800),
                ("pack_handy", "Tiện lợi", 850),
                ("pack_orchard", "Miệt vườn", 900),
                ("pack_pets", "Thú vui", 1000),
                ("pack_karaoke", "Karaoke", 1200),
                ("pack_mid_autumn", "Trung thu", 1400),
                ("pack_seaside", "Ra biển", 1600),
                ("pack_delta", "Miền Tây", 1800),
                ("pack_toys", "Đồ chơi", 2000),
            };

            Assert.AreEqual(expected.Length, packs.Length);
            for (int i = 0; i < expected.Length; i++)
            {
                (string id, string name, int price) = expected[i];
                Assert.AreEqual(id, packs[i].Id);
                AssertName(name, packs[i].ShortName);
                Assert.AreEqual(price, packs[i].Price, id);
                Assert.AreEqual(i + 1, packs[i].SortOrder, id);
            }
        }

        [Test]
        public void Catalog_Project_ListsEveryAssetInOrder()
        {
            ItemCatalogAsset catalog = ProjectCatalog();

            CollectionAssert.AreEqual(
                FindAssets<GoodAsset>().OrderBy(a => a.ToSource().SortOrder), catalog.Goods);
            CollectionAssert.AreEqual(
                FindAssets<DecorAsset>().OrderBy(a => a.ToSource().SortOrder), catalog.Decors);
            CollectionAssert.AreEqual(
                FindAssets<PackAsset>().OrderBy(a => a.ToSource().SortOrder), catalog.Packs);
            Assert.IsTrue(catalog.FallbackModel != null, "Fallback model is not set");
        }

        // design/gdd/gift-machine.md.
        [Test]
        public void Toys_Project_MatchTheGddTable()
        {
            DecorSource[] toys = FindAssets<DecorAsset>().Select(a => a.ToSource())
                .Where(toy => toy.Rarity != DecorRarity.None).OrderBy(toy => toy.SortOrder).ToArray();

            string Names(DecorRarity rarity) =>
                string.Join(", ", toys.Where(toy => toy.Rarity == rarity).Select(toy => toy.ShortName));
            Assert.AreEqual(
                "Chong giấy, Tò he, Tàu giấy, Hũ bi ve, Cào cào lá, Heo đất, Trống ếch, Chuồn tre, Ếch thiếc, Chậu lon, "
                + "Quạt nan", Names(DecorRarity.Common));
            Assert.AreEqual("Tàu thủy, Diều sáo, Đèn cá, Ông Địa, Rối nước, Xích lô", Names(DecorRarity.Rare));
            Assert.AreEqual("Xe lam, Rồng lửa, Mèo lộc", Names(DecorRarity.Epic));
            Assert.IsTrue(toys.All(toy => toy.BuyPrice == 0 && toy.Layer == DecorLayer.Standing && toy.BlocksPath));
        }

        [Test]
        public void ItemAssets_Project_SitDirectlyInTheDataFolder()
        {
            Object[] assets = FindAssets<GoodAsset>()
                .Concat<Object>(FindAssets<DecorAsset>())
                .Concat(FindAssets<PackAsset>())
                .Append(ProjectCatalog())
                .ToArray();

            Assert.AreEqual(117, assets.Length);
            foreach (Object asset in assets)
            {
                Assert.AreEqual(DataFolder + FileName(asset) + ".asset", AssetDatabase.GetAssetPath(asset));
            }
        }

        [Test]
        public void Icons_Project_AreAllDifferentSprites()
        {
            Sprite[] icons = FindAssets<GoodAsset>().Select(a => a.Icon)
                .Concat(FindAssets<DecorAsset>().Select(a => a.Icon))
                .ToArray();

            Assert.AreEqual(88, icons.Length);
            Assert.IsTrue(icons.All(i => i != null), "An icon is missing");
            Assert.AreEqual(88, icons.Distinct().Count());
        }

        // AC-3

        [Test]
        public void Build_ProjectCatalog_HasEveryItemAndNoProblem()
        {
            var problems = new List<DataProblem>();
            Read(ProjectCatalog(), out var goods, out var decors, out var emptySlots);

            var packs = new List<PackSource>();
            ProjectCatalog().ReadPacks(packs, emptySlots);

            ItemCatalog catalog = CatalogRules.Build(goods, decors, packs, problems);

            Assert.IsEmpty(emptySlots);
            Assert.IsEmpty(problems.Select(p => p.Source + ": " + p.Message));
            Assert.AreEqual(24, catalog.GoodsOnSale.Count);
            Assert.AreEqual(44, catalog.DecorOnSale.Count);
            CollectionAssert.AreEqual(
                new[] { 11, 6, 3 },
                new[] { DecorRarity.Common, DecorRarity.Rare, DecorRarity.Epic }
                    .Select(rarity => catalog.Prizes.Count(toy => toy.Rarity == rarity)));

            // Every time of the day has something to look forward to in a new shop and later.
            foreach (BusyTime time in new[] { BusyTime.Morning, BusyTime.Afternoon, BusyTime.Night })
            {
                Assert.GreaterOrEqual(catalog.GoodsOnSale.Count(good => good.BusyTime == time), 4, time.ToString());
            }

            CollectionAssert.AreEqual(
                new[] { 12, 24, 12, 12, 12, 18, 12 }.Concat(Enumerable.Repeat(12, 17)),
                catalog.GoodsOnSale.Select(g => g.BoxProfit));
        }

        // AC-4

        [Test]
        public void TapeIdentity_ProjectGoods_NoTwoAreTheSame()
        {
            GoodAsset[] goods = FindAssets<GoodAsset>();

            Assert.AreEqual(24, goods.Length);
            for (int i = 0; i < goods.Length; i++)
            {
                for (int j = i + 1; j < goods.Length; j++)
                {
                    Assert.IsFalse(HasSameIdentity(goods[i], goods[j]), goods[i].name + " and " + goods[j].name);
                }
            }
        }

        [Test]
        public void SameIdentity_AllThreeEqual_IsReported()
        {
            GoodAsset first = NewGood("good_a");
            GoodAsset second = NewGood("good_b");
            Set(second, "_icon", p => p.objectReferenceValue = first.Icon);

            Assert.IsTrue(HasSameIdentity(first, second));
        }

        [Test]
        public void SameIdentity_OnlyPatternDiffers_IsNotReported()
        {
            GoodAsset first = NewGood("good_a");
            GoodAsset second = NewGood("good_b");
            Set(second, "_icon", p => p.objectReferenceValue = first.Icon);
            Set(second, "_tapePattern", p => p.intValue = (int)TapePattern.Stripes);

            Assert.IsFalse(HasSameIdentity(first, second));
        }

        // Icons are compared by reference.
        private static bool HasSameIdentity(GoodAsset a, GoodAsset b) =>
            ((Color32)a.TapeColor).Equals((Color32)b.TapeColor)
            && a.Icon == b.Icon
            && a.TapePattern == b.TapePattern;

        private static T[] FindAssets<T>() where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { SearchFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .ToArray();

        private static ItemCatalogAsset ProjectCatalog()
        {
            ItemCatalogAsset[] catalogs = FindAssets<ItemCatalogAsset>();
            Assert.AreEqual(1, catalogs.Length, "The project needs exactly one item catalog");
            return catalogs[0];
        }

        private static string FileName(Object asset) =>
            Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(asset));

        private static void AssertName(string expected, string actual) =>
            Assert.AreEqual(
                expected.Normalize(NormalizationForm.FormC), actual.Normalize(NormalizationForm.FormC));

        private static void Read(
            ItemCatalogAsset catalog, out List<GoodSource> goods, out List<DecorSource> decors,
            out List<(string ListName, int Index)> emptySlots)
        {
            goods = new List<GoodSource>();
            decors = new List<DecorSource>();
            emptySlots = new List<(string ListName, int Index)>();
            catalog.ReadSources(goods, decors, emptySlots);
        }

        private static string[] ChangedProperties<T>(T before, T after) =>
            typeof(T).GetProperties()
                .Where(p => !Equals(p.GetValue(before), p.GetValue(after)))
                .Select(p => p.Name)
                .ToArray();

        private static void Set(Object target, string field, Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            write(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Clear(Object target, string field) =>
            Set(target, field, p =>
            {
                if (p.propertyType == SerializedPropertyType.ObjectReference) p.objectReferenceValue = null;
                else p.intValue = 0;
            });

        private T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        private Sprite NewSprite()
        {
            Texture2D texture = Track(new Texture2D(2, 2));
            return Track(Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero));
        }

        private GoodAsset NewGood(string id)
        {
            GoodAsset asset = Track(ScriptableObject.CreateInstance<GoodAsset>());
            Sprite icon = NewSprite();
            Set(asset, "_id", p => p.stringValue = id);
            Set(asset, "_shortName", p => p.stringValue = "Trà đá");
            Set(asset, "_buyPrice", p => p.intValue = 7);
            Set(asset, "_sellPrice", p => p.intValue = 11);
            Set(asset, "_unitsPerBox", p => p.intValue = 13);
            Set(asset, "_sortOrder", p => p.intValue = 17);
            Set(asset, "_icon", p => p.objectReferenceValue = icon);
            Set(asset, "_soundMaterial", p => p.intValue = (int)SoundMaterial.Can);
            return asset;
        }

        private DecorAsset NewDecor(string id)
        {
            DecorAsset asset = Track(ScriptableObject.CreateInstance<DecorAsset>());
            Sprite icon = NewSprite();
            Mesh model = Track(new Mesh());
            Set(asset, "_id", p => p.stringValue = id);
            Set(asset, "_shortName", p => p.stringValue = "Bàn gỗ");
            Set(asset, "_buyPrice", p => p.intValue = 23);
            Set(asset, "_width", p => p.intValue = 3);
            Set(asset, "_depth", p => p.intValue = 4);
            Set(asset, "_sortOrder", p => p.intValue = 29);
            Set(asset, "_icon", p => p.objectReferenceValue = icon);
            Set(asset, "_model", p => p.objectReferenceValue = model);
            return asset;
        }

        private ItemCatalogAsset NewCatalog(GoodAsset[] goods, DecorAsset[] decors)
        {
            ItemCatalogAsset catalog = Track(ScriptableObject.CreateInstance<ItemCatalogAsset>());
            SetList(catalog, "_goods", goods);
            SetList(catalog, "_decors", decors);
            return catalog;
        }

        private static void SetList(Object target, string field, Object[] items) =>
            Set(target, field, list =>
            {
                list.arraySize = items.Length;
                for (int i = 0; i < items.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }
            });

        private readonly struct ExpectedGood
        {
            public readonly string Id;
            public readonly string Name;
            public readonly int Buy;
            public readonly int Sell;
            public readonly int Units;
            public readonly Color32 Color;
            public readonly TapePattern Pattern;
            public readonly SoundMaterial Sound;
            public readonly string Pack;

            public ExpectedGood(
                string id, string name, int buy, int sell, int units, int rgb, TapePattern pattern,
                SoundMaterial sound, string pack = "")
            {
                Id = id;
                Name = name;
                Buy = buy;
                Sell = sell;
                Units = units;
                Color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                Pattern = pattern;
                Sound = sound;
                Pack = pack;
            }
        }

        private readonly struct ExpectedDecor
        {
            public readonly string Id;
            public readonly string Name;
            public readonly int Buy;
            public readonly int Width;
            public readonly int Depth;
            public readonly DecorLayer Layer;
            public readonly string Pack;

            public ExpectedDecor(
                string id, string name, int buy, int width, int depth, DecorLayer layer, string pack = "")
            {
                Id = id;
                Name = name;
                Buy = buy;
                Width = width;
                Depth = depth;
                Layer = layer;
                Pack = pack;
            }
        }
    }
}
