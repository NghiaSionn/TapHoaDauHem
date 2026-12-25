using System;
using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.EditMode.Catalog
{
    /// <summary>AC-1 to AC-3 of item-catalog story 006.</summary>
    public class ItemVisualsTests
    {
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
        public void TryGetGood_TwoGoodsOneDiscontinued_ReturnsEachOwnVisual()
        {
            GoodAsset noodle = NewGood("good_noodle", Color.red, TapePattern.Dots, SoundMaterial.Can);
            GoodAsset candy = NewGood("good_candy", Color.blue, TapePattern.Stripes, SoundMaterial.Candy);
            Set(candy, "_discontinued", p => p.boolValue = true);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new[] { noodle, candy }, new DecorAsset[0]));

            AssertGood(visuals, "good_noodle", noodle, Color.red, TapePattern.Dots, SoundMaterial.Can);
            AssertGood(visuals, "good_candy", candy, Color.blue, TapePattern.Stripes, SoundMaterial.Candy);
        }

        [Test]
        public void TryGetDecor_TwoDecorsOneDiscontinued_ReturnsEachOwnVisual()
        {
            DecorAsset stool = NewDecor("decor_stool", NewMesh());
            DecorAsset rug = NewDecor("decor_rug", NewMesh());
            Set(rug, "_discontinued", p => p.boolValue = true);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new GoodAsset[0], new[] { stool, rug }, NewMesh()));

            AssertDecor(visuals, "decor_stool", stool.Icon, stool.Model);
            AssertDecor(visuals, "decor_rug", rug.Icon, rug.Model);
        }

        [Test]
        public void TryGetGood_DuplicateId_ReturnsTheFirstAsset()
        {
            GoodAsset first = NewGood("good_noodle", Color.red, TapePattern.Dots, SoundMaterial.Can);
            GoodAsset second = NewGood("good_noodle", Color.blue, TapePattern.Stripes, SoundMaterial.Candy);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new[] { first, second }, new DecorAsset[0]));

            AssertGood(visuals, "good_noodle", first, Color.red, TapePattern.Dots, SoundMaterial.Can);
        }

        [Test]
        public void TryGetDecor_DuplicateId_ReturnsTheFirstAsset()
        {
            DecorAsset first = NewDecor("decor_stool", NewMesh());
            DecorAsset second = NewDecor("decor_stool", NewMesh());
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new GoodAsset[0], new[] { first, second }));

            AssertDecor(visuals, "decor_stool", first.Icon, first.Model);
        }

        [Test]
        public void TryGet_KnownIdsAfterWarmUp_DoesNotAllocate()
        {
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(
                new[] { NewGood("good_noodle") }, new[] { NewDecor("decor_stool", NewMesh()) }));
            bool foundGood = false;
            bool foundDecor = false;
            TestDelegate lookUp = () =>
            {
                foundGood = visuals.TryGetGood("good_noodle", out _);
                foundDecor = visuals.TryGetDecor("decor_stool", out _);
            };
            lookUp();

            Assert.That(lookUp, Is.Not.AllocatingGCMemory());
            Assert.IsTrue(foundGood);
            Assert.IsTrue(foundDecor);
        }

        // AC-2

        [Test]
        public void TryGetGood_NoSoundMaterial_ReturnsWrapper()
        {
            GoodAsset silent = NewGood("good_noodle", Color.red, TapePattern.Dots, SoundMaterial.None);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new[] { silent }, new DecorAsset[0]));

            AssertGood(visuals, "good_noodle", silent, Color.red, TapePattern.Dots, SoundMaterial.Wrapper);
        }

        [Test]
        public void TryGetDecor_NoModel_ReturnsTheFallbackModel()
        {
            Mesh fallback = NewMesh();
            DecorAsset bare = NewDecor("decor_stool", null);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new GoodAsset[0], new[] { bare }, fallback));

            AssertDecor(visuals, "decor_stool", bare.Icon, fallback);
        }

        [Test]
        public void TryGet_SoundAndModelSet_KeepsThemOverTheSubstitutes()
        {
            Mesh model = NewMesh();
            GoodAsset good = NewGood("good_soda", Color.red, TapePattern.Plain, SoundMaterial.Can);
            DecorAsset decor = NewDecor("decor_stool", model);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new[] { good }, new[] { decor }, NewMesh()));

            AssertGood(visuals, "good_soda", good, Color.red, TapePattern.Plain, SoundMaterial.Can);
            AssertDecor(visuals, "decor_stool", decor.Icon, model);
        }

        [Test]
        public void TryGetDecor_NoModelAndNoFallback_ReturnsTrueWithNullModel()
        {
            DecorAsset bare = NewDecor("decor_stool", null);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new GoodAsset[0], new[] { bare }));

            Assert.IsTrue(visuals.TryGetDecor("decor_stool", out ItemVisuals.DecorVisual visual));

            Assert.AreSame(bare.Icon, visual.Icon);
            Assert.IsTrue(visual.Model == null);
        }

        [Test]
        public void TryGetDecor_OwnMaterial_ReturnsItAndNullForTheOthers()
        {
            Material paint = Track(new Material(Shader.Find("TapHoa/Clay")));
            DecorAsset lion = NewDecor("decor_lion_head", NewMesh());
            DecorAsset stool = NewDecor("decor_stool", NewMesh());
            Set(lion, "_material", p => p.objectReferenceValue = paint);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(new GoodAsset[0], new[] { lion, stool }));

            Assert.IsTrue(visuals.TryGetDecor("decor_lion_head", out ItemVisuals.DecorVisual painted));
            Assert.IsTrue(visuals.TryGetDecor("decor_stool", out ItemVisuals.DecorVisual clay));

            Assert.AreSame(paint, painted.Material);
            Assert.IsTrue(clay.Material == null);
        }

        // AC-3

        [TestCase("good_unknown")]
        [TestCase("")]
        [TestCase(null)]
        [TestCase("decor_stool")]
        [TestCase("good_broken")]
        public void TryGetGood_UnusableId_ReturnsFalse(string id)
        {
            ItemVisuals visuals = NewVisualsWithRejectedItems();

            Assert.IsFalse(visuals.TryGetGood(id, out _));

            LogAssert.NoUnexpectedReceived();
        }

        [TestCase("decor_unknown")]
        [TestCase("")]
        [TestCase(null)]
        [TestCase("good_noodle")]
        [TestCase("decor_broken")]
        public void TryGetDecor_UnusableId_ReturnsFalse(string id)
        {
            ItemVisuals visuals = NewVisualsWithRejectedItems();

            Assert.IsFalse(visuals.TryGetDecor(id, out _));

            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void TryGet_FirstOfADuplicateIdRejected_ReturnsFalse()
        {
            GoodAsset brokenGood = NewGood("good_noodle");
            DecorAsset brokenDecor = NewDecor("decor_stool", NewMesh());
            Set(brokenGood, "_buyPrice", p => p.intValue = 0);
            Set(brokenDecor, "_buyPrice", p => p.intValue = 0);
            ItemVisuals visuals = NewVisuals(NewCatalogAsset(
                new[] { brokenGood, NewGood("good_noodle") },
                new[] { brokenDecor, NewDecor("decor_stool", NewMesh()) }));

            Assert.IsFalse(visuals.TryGetGood("good_noodle", out _));
            Assert.IsFalse(visuals.TryGetDecor("decor_stool", out _));
        }

        [Test]
        public void Constructor_EmptySlotBetweenItems_KeepsBothItems()
        {
            GoodAsset noodle = NewGood("good_noodle");
            GoodAsset candy = NewGood("good_candy");
            DecorAsset stool = NewDecor("decor_stool", NewMesh());
            DecorAsset rug = NewDecor("decor_rug", NewMesh());
            ItemCatalogAsset asset = NewCatalogAsset(new[] { noodle, null, candy }, new[] { stool, null, rug });
            IItemCatalog catalog = Build(asset);
            ItemVisuals visuals = null;

            Assert.DoesNotThrow(() => visuals = new ItemVisuals(asset, catalog));

            AssertGood(visuals, "good_noodle", noodle, Color.white, TapePattern.Plain, SoundMaterial.Can);
            AssertGood(visuals, "good_candy", candy, Color.white, TapePattern.Plain, SoundMaterial.Can);
            AssertDecor(visuals, "decor_stool", stool.Icon, stool.Model);
            AssertDecor(visuals, "decor_rug", rug.Icon, rug.Model);
        }

        [Test]
        public void Constructor_NullCatalogAsset_Throws()
        {
            IItemCatalog catalog = Build(NewCatalogAsset(new GoodAsset[0], new DecorAsset[0]));

            var thrown = Assert.Throws<ArgumentNullException>(() => new ItemVisuals(null, catalog));

            Assert.AreEqual("catalogAsset", thrown.ParamName);
        }

        [Test]
        public void Constructor_NullCatalog_Throws()
        {
            ItemCatalogAsset asset = NewCatalogAsset(new GoodAsset[0], new DecorAsset[0]);

            var thrown = Assert.Throws<ArgumentNullException>(() => new ItemVisuals(asset, null));

            Assert.AreEqual("catalog", thrown.ParamName);
        }

        private static void AssertGood(
            ItemVisuals visuals, string id, GoodAsset expected, Color color, TapePattern pattern,
            SoundMaterial material)
        {
            Assert.IsTrue(visuals.TryGetGood(id, out ItemVisuals.GoodVisual visual), id);
            Assert.AreSame(expected.Icon, visual.Icon, id);
            Assert.AreEqual(color, visual.TapeColor, id);
            Assert.AreEqual(pattern, visual.TapePattern, id);
            Assert.AreEqual(material, visual.SoundMaterial, id);
        }

        private static void AssertDecor(ItemVisuals visuals, string id, Sprite icon, Mesh model)
        {
            Assert.IsTrue(visuals.TryGetDecor(id, out ItemVisuals.DecorVisual visual), id);
            Assert.AreSame(icon, visual.Icon, id);
            Assert.AreSame(model, visual.Model, id);
        }

        private static IItemCatalog Build(ItemCatalogAsset asset)
        {
            var goods = new List<GoodSource>();
            var decors = new List<DecorSource>();
            asset.ReadSources(goods, decors, new List<(string ListName, int Index)>());
            return CatalogRules.Build(goods, decors, new List<DataProblem>());
        }

        private static ItemVisuals NewVisuals(ItemCatalogAsset asset) => new ItemVisuals(asset, Build(asset));

        // One good and one decor item that pass, and one of each rejected for a missing icon.
        private ItemVisuals NewVisualsWithRejectedItems()
        {
            GoodAsset brokenGood = NewGood("good_broken");
            DecorAsset brokenDecor = NewDecor("decor_broken", NewMesh());
            Set(brokenGood, "_icon", p => p.objectReferenceValue = null);
            Set(brokenDecor, "_icon", p => p.objectReferenceValue = null);
            return NewVisuals(NewCatalogAsset(
                new[] { NewGood("good_noodle"), brokenGood },
                new[] { NewDecor("decor_stool", NewMesh()), brokenDecor }));
        }

        private static void Set(Object target, string field, Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            write(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        private Mesh NewMesh() => Track(new Mesh());

        private Sprite NewSprite()
        {
            Texture2D texture = Track(new Texture2D(2, 2));
            return Track(Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero));
        }

        private GoodAsset NewGood(
            string id, Color? color = null, TapePattern pattern = TapePattern.Plain,
            SoundMaterial material = SoundMaterial.Can)
        {
            GoodAsset asset = Track(ScriptableObject.CreateInstance<GoodAsset>());
            Sprite icon = NewSprite();
            Set(asset, "_id", p => p.stringValue = id);
            Set(asset, "_shortName", p => p.stringValue = "Mì");
            Set(asset, "_tapeColor", p => p.colorValue = color ?? Color.white);
            Set(asset, "_tapePattern", p => p.intValue = (int)pattern);
            Set(asset, "_icon", p => p.objectReferenceValue = icon);
            Set(asset, "_soundMaterial", p => p.intValue = (int)material);
            return asset;
        }

        private DecorAsset NewDecor(string id, Mesh model)
        {
            DecorAsset asset = Track(ScriptableObject.CreateInstance<DecorAsset>());
            Sprite icon = NewSprite();
            Set(asset, "_id", p => p.stringValue = id);
            Set(asset, "_shortName", p => p.stringValue = "Ghế");
            Set(asset, "_icon", p => p.objectReferenceValue = icon);
            Set(asset, "_model", p => p.objectReferenceValue = model);
            return asset;
        }

        private ItemCatalogAsset NewCatalogAsset(GoodAsset[] goods, DecorAsset[] decors, Mesh fallback = null)
        {
            ItemCatalogAsset asset = Track(ScriptableObject.CreateInstance<ItemCatalogAsset>());
            SetList(asset, "_goods", goods);
            SetList(asset, "_decors", decors);
            Set(asset, "_fallbackModel", p => p.objectReferenceValue = fallback);
            return asset;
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
    }
}
