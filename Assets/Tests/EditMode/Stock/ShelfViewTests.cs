using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.EditMode.Stock
{
    /// <summary>Shelves story 005: the goods and the picture of one shelf, drawn from the rules.</summary>
    public class ShelfViewTests
    {
        private const float Tolerance = 0.0005f;

        private ShelfRig _rig;
        private Eye _eye;
        private FakeScreen _screen;
        private FakeShelfSwap _swap;
        private GoodModel[] _models;
        private ShelfView _view;

        [SetUp]
        public void SetUp()
        {
            _rig = new ShelfRig();
            _swap = new FakeShelfSwap();
            _models = new[] { "noodle", "soda" }.Select(CreateModel).ToArray();
            _eye = new Eye();
            _screen = new FakeScreen { PixelsPerDp = 2.5f };
            _view = Create();
            Bind(slotsPerRow: 6);
        }

        [TearDown]
        public void TearDown()
        {
            _view.Unbind();
            Object.DestroyImmediate(_view.gameObject);
            foreach (GoodModel model in _models)
            {
                Object.DestroyImmediate(model.SignMaterial);
                Object.DestroyImmediate(model.gameObject);
            }
        }

        // design/gdd/unlocks.md, core rule 12
        [Test]
        public void LateTick_ShelfTurns_ShowsTheNewSideAfterHalfAndGoesBackWhenThePlayerLeaves()
        {
            Tick(0);
            Assert.IsFalse(Sign().gameObject.activeSelf);
            Assert.AreSame(_models[0].SignMaterial, Sign().sharedMaterial);
            Sprite old = SignIcon().sprite;
            (_swap.TurningShelfId, _swap.HomelessGoodId, _swap.Progress) = (ShelfRig.Noodle, ShelfRig.SodaGood, 0.4f);
            Tick(0);
            Assert.IsTrue(Sign().gameObject.activeSelf);
            Assert.AreEqual(72f, Quaternion.Angle(Quaternion.identity, Sign().transform.localRotation), 0.1f);
            Assert.AreSame(_models[0].SignMaterial, Sign().sharedMaterial);

            _swap.Progress = 0.6f;
            Tick(0);
            Assert.AreEqual(72f, Quaternion.Angle(Quaternion.identity, Sign().transform.localRotation), 0.1f);
            Assert.AreSame(_models[1].SignMaterial, Sign().sharedMaterial);
            Assert.AreNotSame(old, SignIcon().sprite);

            (_swap.TurningShelfId, _swap.Progress) = (null, 0f);
            _rig.Clock.GameDelta = 0.05f;
            for (int i = 0; i < 3; i++) Tick(0.05);
            Assert.AreSame(_models[0].SignMaterial, Sign().sharedMaterial);
            Assert.AreSame(old, SignIcon().sprite);
            Assert.AreEqual(Quaternion.identity, Sign().transform.localRotation);
            Assert.IsFalse(Sign().gameObject.activeSelf);
        }

        [Test]
        public void GoodChanged_BareShelf_ShowsTheNewUnitsAndBounces()
        {
            _view.Unbind();
            Object.DestroyImmediate(_view.gameObject);
            _rig = new ShelfRig(withoutShelf: "soda");
            _view = Create();
            Bind(slotsPerRow: 6);
            Assert.AreEqual(12, Items().Count(item => item.GetComponent<GoodModel>().Good == _models[0].Good));

            Assert.IsTrue(_rig.Shelves.TrySetGood(ShelfRig.Noodle, ShelfRig.SodaGood));
            Tick(0.125);

            Assert.AreEqual(12, Items().Count(item => item.GetComponent<GoodModel>().Good == _models[1].Good));
            Assert.AreEqual(12, Items().Count);
            Assert.IsEmpty(Shown());
            Assert.AreSame(_models[1].SignMaterial, Sign().sharedMaterial);
            Assert.AreEqual(1.2f, Sign().transform.localScale.x, Tolerance);
            Assert.IsTrue(_rig.Shelves.TryStock(ShelfRig.Noodle, ShelfRig.SodaGood, 6, out _));
            Tick(1);
            CollectionAssert.AreEqual(new[] { 0 }, Shown());
        }

        // Core rule 14
        [Test]
        public void LateTick_HoldingGoodsWithoutAShelf_OnlyABareShelfShowsThem()
        {
            Tick(0);
            Sprite own = Icon().sprite;
            _swap.HomelessGoodId = ShelfRig.SodaGood;
            Tick(0);
            Assert.AreNotSame(own, Icon().sprite);

            _rig.StockLanded(1);
            Tick(0);
            Assert.AreSame(own, Icon().sprite);
        }

        [Test]
        public void LateTick_StockedShelf_ShowsTheFirstSlots()
        {
            _rig.StockLanded(7);
            Tick(1);

            CollectionAssert.AreEqual(Enumerable.Range(0, 7), Shown());
            Assert.AreEqual(new Vector3(2.5f, 0.68f, 1f), Items()[6].position);
            Assert.Less(Vector3.Distance(Items()[6].position, _view.SlotPosition(6)), Tolerance);
        }

        // AC-SHF-16
        [Test]
        public void Taken_OneOfSix_OnlySlotFiveGetsSmallerAndGoes()
        {
            _rig.StockLanded(6);
            Tick(1);
            _rig.Take();

            Tick(0.06);
            Assert.AreEqual(0.5f, Items()[5].localScale.x, Tolerance);
            CollectionAssert.AreEqual(Enumerable.Range(0, 6), Shown());
            Tick(0.06);

            CollectionAssert.AreEqual(Enumerable.Range(0, 5), Shown());
            Assert.IsTrue(Items().Take(5).All(item => item.localScale == Vector3.one));
        }

        [Test]
        public void Stocked_UnitInTheAir_ShowsWhenItLandsAndSquashes()
        {
            _rig.Stock(1);
            Tick(0.2);
            Assert.IsEmpty(Shown());

            Tick(0.05);
            CollectionAssert.AreEqual(new[] { 0 }, Shown());
            Assert.AreEqual(1f, Items()[0].localScale.y, Tolerance);
            Tick(0.1);
            Assert.AreEqual(0.9f, Items()[0].localScale.y, Tolerance);
            Tick(0.1);
            Assert.AreEqual(1f, Items()[0].localScale.y, Tolerance);
        }

        // Carry-stock story 005, AC-CAR-32.
        [Test]
        public void Launch_UnitInTheAir_FliesInAnArcIntoItsPlace()
        {
            var from = new Vector3(3f, 1f, -1f);
            _rig.Stock(1);
            _view.Launch(0, from, 0.25f);
            Tick(0);
            Assert.Less(Vector3.Distance(from, Items()[0].position), Tolerance);
            CollectionAssert.AreEqual(new[] { 0 }, Shown());

            Tick(0.125);
            Vector3 middle = (from + _view.SlotPosition(0)) / 2f + Vector3.up * 0.3f;
            Assert.Less(Vector3.Distance(middle, Items()[0].position), Tolerance);

            Tick(0.125);
            Assert.Less(Vector3.Distance(_view.SlotPosition(0), Items()[0].position), Tolerance);
            Tick(1);
            Assert.Less(Vector3.Distance(_view.SlotPosition(0), Items()[0].position), Tolerance);
        }

        // AC-CAR-25: the clock stands still on the way.
        [Test]
        public void Launch_ClockStops_FliesOnFromTheSamePlace()
        {
            _rig.Stock(1);
            _view.Launch(0, new Vector3(3f, 1f, -1f), 0.25f);
            Tick(0.1);
            Vector3 place = Items()[0].position;

            for (int i = 0; i < 30; i++) Tick(0);
            Assert.AreEqual(place, Items()[0].position);

            Tick(0.1);
            Assert.Greater(Vector3.Distance(_view.SlotPosition(0), Items()[0].position), 0.05f);
            Tick(0.05);
            Assert.Less(Vector3.Distance(_view.SlotPosition(0), Items()[0].position), Tolerance);
        }

        [Test]
        public void Taken_UnitThatIsSeenFlying_GetsSmallerWhereItIs()
        {
            _rig.Stock(1);
            _view.Launch(0, new Vector3(3f, 1f, -1f), 0.25f);
            Tick(0.1);
            Vector3 place = Items()[0].position;
            _rig.Take();

            Tick(0.06);
            Assert.AreEqual(place, Items()[0].position);
            Assert.AreEqual(0.5f, Items()[0].localScale.x, Tolerance);
            Tick(0.06);
            Assert.IsEmpty(Shown());

            // The next unit in this slot stands where it should.
            _rig.StockLanded(1);
            Tick(1);
            Assert.Less(Vector3.Distance(_view.SlotPosition(0), Items()[0].position), Tolerance);
        }

        [Test]
        public void Launch_UnitThatIsGoneAlready_DoesNothing()
        {
            _rig.Stock(1);
            _rig.Take();
            _view.Launch(0, Vector3.zero, 0.25f);

            Tick(1);

            Assert.IsEmpty(Shown());
        }

        [Test]
        public void Taken_UnitInTheAir_ShowsNothing()
        {
            _rig.Stock(1);
            Tick(0.1);
            _rig.Take();

            Tick(0.01);
            Assert.IsEmpty(Shown());
            Tick(1);
            Assert.IsEmpty(Shown());
        }

        // Taken in the air at 0.1 s, or in the middle of its landing at 0.35 s.
        [TestCase(0.1)]
        [TestCase(0.35)]
        public void PutBack_UnitTakenBeforeItStoodStill_StandsAtOnce(double takenAt)
        {
            _rig.Stock(1);
            if (takenAt > 0.25) Tick(0.25);
            Tick(takenAt > 0.25 ? takenAt - 0.25 : takenAt);
            _rig.Shelves.PutBack(_rig.Take());

            Tick(0.01);

            CollectionAssert.AreEqual(new[] { 0 }, Shown());
            Assert.AreEqual(Vector3.one, Items()[0].localScale);
        }

        [Test]
        public void PutBack_Unit_IsThereAtOnce()
        {
            _rig.StockLanded(2);
            Ticket ticket = _rig.Take();
            Tick(0.06);
            _rig.Shelves.PutBack(ticket);

            Tick(0.01);

            CollectionAssert.AreEqual(new[] { 0, 1 }, Shown());
            Assert.AreEqual(Vector3.one, Items()[1].localScale);
        }

        [Test]
        public void FullLanded_WholeShelf_SquashesThreePercent()
        {
            Transform model = _view.transform.Find("Model");
            _rig.Stock(12);
            Tick(0.25);
            Assert.AreEqual(1f, model.localScale.y, Tolerance);
            Tick(0.075);
            Assert.AreEqual(0.97f, model.localScale.y, Tolerance);
            Tick(0.075);
            Assert.AreEqual(1f, model.localScale.y, Tolerance);
        }

        // All four shelves tell the same views.
        [Test]
        public void Events_OfAnotherShelf_ChangeNothing()
        {
            Transform model = _view.transform.Find("Model");
            _rig.StockLanded(6);
            Tick(1);

            // In the air, landing, and full.
            for (int i = 0; i < 12; i++) _rig.Shelves.TryStock(ShelfRig.Soda, ShelfRig.SodaGood, 6, out _);
            Tick(0.1);
            CollectionAssert.AreEqual(Enumerable.Range(0, 6), Shown());
            _rig.Events.Clear();
            Tick(0.15);
            CollectionAssert.Contains(_rig.Events, "full shelf_soda");
            Tick(0.075);
            Assert.IsTrue(Items().Take(6).All(item => item.localScale == Vector3.one));
            Assert.AreEqual(Vector3.one, model.localScale);

            // Slot 11 gets smaller there, and stays empty here.
            Tick(1);
            _rig.Take(ShelfRig.Soda);
            Tick(0.06);
            CollectionAssert.AreEqual(Enumerable.Range(0, 6), Shown());
        }

        // The goods stand still while the clock does.
        [Test]
        public void LateTick_ClockStands_NothingMoves()
        {
            _rig.StockLanded(1);
            Tick(1);
            _rig.Take();
            Tick(0.06);
            Vector3 before = Items()[0].localScale;
            Vector3 icon = Icon().transform.position;

            for (int i = 0; i < 30; i++) Tick(0);

            Assert.AreEqual(before, Items()[0].localScale);
            Assert.AreEqual(icon, Icon().transform.position);
        }

        [Test]
        public void Icon_ThreeLevels_IsLargeSmallAndGone()
        {
            Tick(0);
            float empty = WidthInDp();
            _rig.StockLanded(2);
            Tick(1);
            float low = WidthInDp();
            _rig.StockLanded(1);
            Tick(1);

            Assert.IsFalse(Icon().enabled);
            Assert.Greater(empty, low + 8f);
            Assert.Greater(low, 32f);
        }

        // design/gdd/shelves.md asks for 32 dp of drawing, and the smaller icon is 40 dp with its empty edge.
        [Test]
        public void Icon_EachGood_DrawingIsWideEnough(
            [Values("noodle", "soda", "snack", "candy", "coffee", "fish_sauce", "melon_seed")] string good)
        {
            var picture = new Texture2D(1, 1);
            picture.LoadImage(System.IO.File.ReadAllBytes($"Assets/TapHoa/Data/Icons/icon_good_{good}.png"));
            Color32[] pixels = picture.GetPixels32();
            int width = picture.width;
            int drawn = Enumerable.Range(0, width)
                .Count(x => Enumerable.Range(0, picture.height).Any(y => pixels[y * width + x].a > 127));
            Object.DestroyImmediate(picture);

            Assert.GreaterOrEqual(40f * drawn / width, 32f);
        }

        // The size is one on the screen, whatever the screen and the distance are.
        [TestCase(720f, 1.5f, 6.6f)]
        [TestCase(1440f, 4f, 6.6f)]
        [TestCase(1080f, 2.5f, 12f)]
        public void Icon_AnyScreen_HasTheSameWidthInDp(float height, float pixelsPerDp, float eyeHeight)
        {
            _rig.StockLanded(1);
            Tick(1);
            float expected = WidthInDp();
            _screen.SizePixels = new System.Numerics.Vector2(height * 2f, height);
            _screen.PixelsPerDp = pixelsPerDp;
            _eye.Pose = new CameraPose(new System.Numerics.Vector2(2f, -8f), eyeHeight, 50f, 0f, 60f);

            Tick(0);

            Assert.AreEqual(expected, WidthInDp(), 0.05f);
        }

        [Test]
        public void Icon_EmptyShelf_GoesUpAndDownOnceASecond()
        {
            _rig.Clock.GameTime = 10;
            Tick(0);
            float down = Icon().transform.position.y;
            Tick(0.5);
            float up = Icon().transform.position.y;
            Tick(0.5);

            Assert.Greater(up, down + 0.03f);
            Assert.AreEqual(down, Icon().transform.position.y, Tolerance);
        }

        [Test]
        public void Icon_LowShelf_StandsStill()
        {
            _rig.StockLanded(2);
            Tick(1);
            Vector3 before = Icon().transform.position;
            Tick(0.4);

            Assert.AreEqual(before, Icon().transform.position);
        }

        [Test]
        public void Icon_CameraHasNoPictureYet_IsNotShown()
        {
            _eye.Pose = default;
            Tick(0);

            Assert.IsFalse(Icon().enabled);
        }

        [Test]
        public void Bind_ModelWithTooFewPlaces_Throws()
        {
            ShelfView other = Create();
            try
            {
                Assert.Throws<InvalidOperationException>(() => other.Bind(
                    _rig.Shelves, _rig.Info(), _swap, Visuals(), _models, _rig.Clock, _eye, _screen, slotsPerRow: 4));
            }
            finally
            {
                Object.DestroyImmediate(other.gameObject);
            }
        }

        [Test]
        public void Unbind_CalledTwice_HearsNothingMore()
        {
            _view.Unbind();
            _view.Unbind();
            _rig.Stock(12);
            _rig.Wait(0.25);
            _rig.Clock.GameTime += 0.075;
            _view.LateTick();

            // Not told about the flight, so the goods are just there, and nothing squashes.
            Assert.AreEqual(12, Shown().Count);
            Assert.AreEqual(Vector3.one, _view.transform.Find("Model").localScale);
        }

        // AC-KIND-03 and 04 of design/gdd/shelf-kinds.md.
        [Test]
        public void LateTick_ABetterShelfIsBought_ChangesOnlyTheFurniture()
        {
            var kinds = new FakeShelfKinds();
            _view.Unbind();
            _view.Bind(_rig.Shelves, _rig.Info(), _swap, Visuals(), _models, _rig.Clock, _eye, _screen, 6, kinds);
            var furniture = _view.transform.Find("Model/Furniture").GetComponent<MeshFilter>();
            int shown = Shown().Count;
            Assert.AreEqual("Kind 0", furniture.sharedMesh.name);

            kinds.Set(_rig.Info().GoodId, ShelfKind.Hanging);
            _view.LateTick();

            Assert.AreEqual("Kind 2", furniture.sharedMesh.name);
            Assert.AreEqual(shown, Shown().Count);
            kinds.Set(_rig.Info().GoodId, ShelfKind.Wood);
            _view.LateTick();
            Assert.AreEqual("Kind 0", furniture.sharedMesh.name);
        }

        // AC-KIND-10: the goods stand on the boards of the shelf that is shown, and lean as it does.
        [Test]
        public void LateTick_TheFreezerIsBought_MovesTheGoodsAndTheMarksToItAndBack()
        {
            var kinds = new FakeShelfKinds();
            _view.Unbind();
            _view.Bind(_rig.Shelves, _rig.Info(), _swap, Visuals(), _models, _rig.Clock, _eye, _screen, 6, kinds);
            Transform item = Items()[Items().Count - _rig.Info().Capacity]; // The first binding left its own.
            Vector3 before = _view.SlotPosition(0);
            Transform mark = _view.transform.Find("Model/Busy Mark");
            float markBefore = mark.localPosition.y;

            kinds.Set(_rig.Info().GoodId, ShelfKind.Freezer);
            _view.LateTick();

            System.Numerics.Vector3 place = ShelfForms.PlaceOf(ShelfKind.Freezer, 0, 1.2f, 0.75f).Position;
            Vector3 expected = _view.transform.Find("Model").TransformPoint(new Vector3(place.X, place.Y, place.Z));
            Assert.Less(Vector3.Distance(expected, _view.SlotPosition(0)), Tolerance);
            Assert.Less(Vector3.Distance(expected, item.position), Tolerance);
            Assert.AreEqual(55f, Quaternion.Angle(Quaternion.identity, item.localRotation), 0.1f);
            Assert.Less(mark.localPosition.y, markBefore);

            kinds.Set(_rig.Info().GoodId, ShelfKind.Wood);
            _view.LateTick();
            Assert.Less(Vector3.Distance(before, item.position), Tolerance);
            Assert.AreEqual(Quaternion.identity, item.localRotation);
            Assert.AreEqual(markBefore, mark.localPosition.y, Tolerance);
        }

        private static ItemVisuals Visuals()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ItemCatalogAsset>("Assets/TapHoa/Data/ItemCatalog.asset");
            var goods = new List<GoodSource>();
            var decors = new List<DecorSource>();
            asset.ReadSources(goods, decors, new List<(string, int)>());
            return new ItemVisuals(asset, CatalogRules.Build(goods, decors, new List<DataProblem>()));
        }

        private void Bind(int slotsPerRow) =>
            _view.Bind(
            _rig.Shelves, _rig.Info(), _swap, Visuals(), _models, _rig.Clock, _eye, _screen, slotsPerRow);

        private static ShelfView Create()
        {
            var shelf = new GameObject("Shelf", typeof(SpotMarker));
            shelf.transform.position = new Vector3(3f, 0f, 1f);
            var view = shelf.AddComponent<ShelfView>();
            Transform model = Part("Model", shelf.transform);
            Transform slots = Part("Slots", model);
            var serialized = new SerializedObject(view);
            serialized.FindProperty("_model").objectReferenceValue = model;
            serialized.FindProperty("_slotOrigin").objectReferenceValue = slots;
            Transform sign = Part("Sign", model);
            serialized.FindProperty("_sign").objectReferenceValue = sign.gameObject.AddComponent<MeshRenderer>();
            serialized.FindProperty("_signIcon").objectReferenceValue =
                Part("Sign Icon", sign).gameObject.AddComponent<SpriteRenderer>();
            serialized.FindProperty("_busyMark").objectReferenceValue = Part("Busy Mark", model).gameObject;
            serialized.FindProperty("_furniture").objectReferenceValue =
                Part("Furniture", model).gameObject.AddComponent<MeshFilter>();
            serialized.FindProperty("_cup").objectReferenceValue =
                Part("Cup", model).gameObject.AddComponent<MeshFilter>();
            SerializedProperty cups = serialized.FindProperty("_cupMeshes");
            cups.arraySize = 3;
            for (int i = 0; i < 3; i++) cups.GetArrayElementAtIndex(i).objectReferenceValue = new Mesh { name = "Cup " + i };
            SerializedProperty meshes = serialized.FindProperty("_kindMeshes");
            int kinds = System.Enum.GetValues(typeof(ShelfKind)).Length;
            meshes.arraySize = kinds;
            for (int i = 0; i < kinds; i++) meshes.GetArrayElementAtIndex(i).objectReferenceValue = new Mesh { name = "Kind " + i };
            SerializedProperty rows = serialized.FindProperty("_rowHeights");
            rows.arraySize = 2;
            rows.GetArrayElementAtIndex(0).floatValue = 0.21f;
            rows.GetArrayElementAtIndex(1).floatValue = 0.68f;
            serialized.FindProperty("_icon").objectReferenceValue =
                Part("Icon", shelf.transform).gameObject.AddComponent<SpriteRenderer>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static Transform Part(string name, Transform parent)
        {
            Transform part = new GameObject(name).transform;
            part.SetParent(parent, false);
            return part;
        }

        private void Tick(double seconds)
        {
            _rig.Wait(seconds);
            _view.LateTick();
        }

        private static GoodModel CreateModel(string name)
        {
            var model = new GameObject("Model " + name).AddComponent<GoodModel>();
            var serialized = new SerializedObject(model);
            serialized.FindProperty("_good").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GoodAsset>($"Assets/TapHoa/Data/good_{name}.asset");
            serialized.FindProperty("_signMaterial").objectReferenceValue =
                new Material(Shader.Find("Universal Render Pipeline/Lit"));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return model;
        }

        private Renderer Sign() => _view.transform.Find("Model/Sign").GetComponent<MeshRenderer>();

        private SpriteRenderer SignIcon() => Sign().GetComponentInChildren<SpriteRenderer>(true);

        private SpriteRenderer Icon() => _view.transform.Find("Icon").GetComponent<SpriteRenderer>();

        // Of the whole picture, measured through a real camera of the same pose.
        private float WidthInDp()
        {
            Assert.IsTrue(Icon().enabled);
            var camera = new GameObject("Eye").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(
                new Vector3(_eye.Pose.Floor.X, _eye.Pose.Height, _eye.Pose.Floor.Y),
                Quaternion.Euler(_eye.Pose.PitchDegrees, 0f, 0f));
            camera.fieldOfView = _eye.Pose.VerticalFov;
            camera.aspect = _screen.SizePixels.X / _screen.SizePixels.Y;
            Transform icon = Icon().transform;
            float half = Icon().sprite.bounds.size.x / 2f;
            float left = camera.WorldToViewportPoint(icon.TransformPoint(new Vector3(-half, 0f))).x;
            float right = camera.WorldToViewportPoint(icon.TransformPoint(new Vector3(half, 0f))).x;
            Object.DestroyImmediate(camera.gameObject);
            return (right - left) * _screen.SizePixels.X / _screen.PixelsPerDp;
        }

        private List<Transform> Items() => _view.transform.Find("Model/Slots").Cast<Transform>()
            .Where(child => child.name.StartsWith("Item ")).ToList();

        private List<int> Shown() => Items().Select((item, i) => (item, i))
            .Where(pair => pair.item.gameObject.activeSelf).Select(pair => pair.i).ToList();

        private sealed class Eye : ICameraRig
        {
            public CameraPose Pose { get; set; } =
                new CameraPose(new System.Numerics.Vector2(3f, -5f), 6.6f, 50f, 0f, 60f);

            public bool IsSettled => true;
        }
    }
}
