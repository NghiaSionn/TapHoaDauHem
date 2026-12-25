using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.PlayMode.App;
using TapHoa.Tests.PlayMode.Control;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;
using NVector2 = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Feature
{
    /// <summary>Decorate mode stories 003 and 004, computer panel story 003: buying and placing decor in the real shop.</summary>
    /// <remarks>The frames of these tests have a length of their own, so a second of the shop takes no second.</remarks>
    public class GameRootDecorTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const string Stool = "decor_plastic_stool";
        private const string Rug = "decor_rug";
        private const float Frame = 0.05f;
        private const float Tolerance = 0.001f;

        // Clear floor in the middle of the shop.
        private static readonly Cell Free = new Cell(6, 6);

        private int _originalFrameRate;
        private int _touchId;
        private Action _step;

        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded) yield return SceneManager.UnloadSceneAsync(ShopScene);
            Application.targetFrameRate = _originalFrameRate;
        }

        // From the computer to a stool that stands in the shop.
        [UnityTest]
        public IEnumerator Player_BuysAStoolAndPlacesIt_AndTheShopKeepsIt()
        {
            yield return LoadShop();
            Money().Add(100, MoneyReason.Sale);
            int before = Money().Balance;
            StandAtTheComputer();
            Assert.IsTrue(Panel().IsOpen);
            Click(PanelButton("_decorTab"));
            Run(0.5f);
            Assert.IsTrue(CellOf(Stool).gameObject.activeInHierarchy);
            Assert.IsFalse(CellOf("good_noodle").gameObject.activeInHierarchy);

            Tap(CellOf(Stool));
            Assert.AreEqual(before - 60, Money().Balance);
            Assert.AreEqual(1, LayoutOf().Tray.Count);
            Run(0.1f);
            Assert.AreEqual(1, FlyingPictures().Length, "On its way to the button");
            Assert.IsFalse(Dot().activeInHierarchy, "It has not arrived yet");
            Run(0.6f);
            Assert.IsEmpty(FlyingPictures());
            Assert.IsTrue(Dot().activeInHierarchy);
            Assert.AreEqual("1", Dot().GetComponentInChildren<TMP_Text>().text);

            Walk(new NVector2(1.5f, 0.4f));
            Assert.IsFalse(Panel().IsOpen);
            Click(Read<HudView>("_hudView"), "_decorate");
            Run(0.6f);
            Assert.IsTrue(Mode().IsActive);
            TraySlot slot = Slots().Single();
            Assert.IsFalse(slot.Badge.activeSelf, "One piece needs no number");

            DragFromTray(0, Free);
            Assert.IsTrue(Mode().Preview.IsValid);
            Assert.AreEqual(1, ColoredCells().Length);
            Assert.AreEqual(View<DecorGridView, Sprite>("_decorGridView", "_plain"), ColoredCells()[0].sprite);
            Assert.Greater(ColoredCells()[0].color.g, ColoredCells()[0].color.r);
            Assert.IsTrue(Ghost().activeInHierarchy);
            Release();
            Run(0.5f);
            Assert.AreEqual(Free, LayoutOf().Placed.Single().Origin);
            Assert.IsFalse(Ghost().activeInHierarchy);
            Assert.IsEmpty(ColoredCells());
            Assert.IsEmpty(Slots());
            Transform piece = Pieces().Single();
            Assert.Less(Vector3.Distance(FloorSpace.ToUnity(LayoutOf().CellCenter(Free)), piece.position), Tolerance);
            Assert.Less(Vector3.Distance(Vector3.one, piece.localScale), Tolerance);

            Click(Screen(), "_exit");
            Run(0.6f);
            Assert.IsFalse(Mode().IsActive);
            Assert.IsFalse(Screen().GetComponent<Canvas>().enabled);
            Assert.IsFalse(Lines().activeInHierarchy);
            Read<SaveService>("_saveService").SaveNowBlocking();

            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();
            _step();
            Assert.AreEqual(1, Pieces().Length, "Still there after a restart");
        }

        // Unlocks story 005: AC-PNL-27 and AC-UNL-19 in the real shop.
        [UnityTest]
        public IEnumerator Player_OpensAPack_AndItsCellBecomesGoods()
        {
            yield return LoadShop();
            Money().Add(200 - Money().Balance, MoneyReason.Sale);
            StandAtTheComputer();
            PanelCellView pack = CellOf("pack_coffee");
            Assert.AreEqual("150k", pack.Price.text);
            Assert.AreEqual(1f, pack.BarFill.localScale.x, Tolerance);
            Assert.AreEqual(0.8f, CellOf("pack_old_alley").BarFill.localScale.x, Tolerance, "200 of 250");
            Assert.AreEqual(0.5f, CellOf("pack_tet").BarFill.localScale.x, Tolerance, "200 of 400");
            Assert.Greater(pack.Icon.color.a, CellOf("pack_tet").Icon.color.a, "What can be opened stands out");
            Assert.AreEqual(0f, pack.Icon.color.maxColorComponent, Tolerance, "Only a dark shape");
            var dot = View<PanelView, GameObject>("_panelView", "_decorDot");
            Assert.IsFalse(dot.activeSelf);

            Vector2 place = pack.GetComponent<RectTransform>().anchoredPosition;

            Tap(pack);
            _step();

            // Unity removes the old cell at the end of the frame.
            yield return null;
            Assert.AreEqual(50, Money().Balance);
            Assert.IsNull(Read<PanelView>("_panelView").GetComponentsInChildren<PanelCellView>(true)
                .FirstOrDefault(cell => cell.name == "pack_coffee"));
            PanelCellView coffee = CellOf("good_coffee");
            Assert.IsTrue(coffee.gameObject.activeInHierarchy);
            Assert.IsTrue(coffee.Shade.gameObject.activeSelf, "The colours are still rising");
            Assert.IsTrue(dot.activeSelf);
            Assert.Less(
                Vector2.Distance(place, coffee.GetComponent<RectTransform>().anchoredPosition), Tolerance,
                "The new goods stand where the pack was");
            Run(1f);
            Assert.IsFalse(coffee.Shade.gameObject.activeSelf);
            Assert.AreEqual("24k", coffee.Price.text);
            Assert.AreEqual(View<PanelView, Sprite>("_panelView", "_shelfReason"), coffee.Reason.sprite);
            Assert.IsTrue(coffee.Reason.gameObject.activeSelf, "No shelf sells it yet");

            Click(PanelButton("_decorTab"));
            Run(0.5f);
            Assert.IsFalse(dot.activeSelf);
            Assert.IsTrue(CellOf("decor_deck_chair").gameObject.activeInHierarchy);
            Assert.AreEqual(
                View<PanelView, Sprite>("_panelView", "_longFootprint"), CellOf("decor_deck_chair").Footprint.sprite);
        }

        // The model of a stowed piece is used again for the next one, so the material must follow the piece.
        [UnityTest]
        public IEnumerator Piece_WithAPictureOfItsOwn_IsDrawnWithIt_AndTheNextOneIsNot()
        {
            const string lion = "decor_lion_head";
            yield return LoadShop();
            Read<ItemVisuals>("_itemVisuals").TryGetDecor(lion, out ItemVisuals.DecorVisual painted);
            Assert.IsTrue(painted.Material != null, "The lion head has a picture of its own");

            AddAndPlace(lion, Free);
            _step();
            Assert.AreSame(painted.Material, Pieces().Single().GetComponent<MeshRenderer>().sharedMaterial);

            Assert.IsTrue(LayoutOf().Stow(LayoutOf().Placed.Single().Id).Ok);
            AddAndPlace(Stool, Free);
            _step();
            Material clay = Part("_template").GetComponent<MeshRenderer>().sharedMaterial;
            Assert.AreSame(clay, Pieces().Single().GetComponent<MeshRenderer>().sharedMaterial);
            Assert.AreNotSame(painted.Material, clay);

            Read<DecorateMode>("_decorateMode").TryEnter();
            Run(0.6f);
            LayoutOf().AddToTray(lion, 60);
            _step();
            DragFromTray(0, new Cell(Free.X + 2, Free.Z));
            Assert.AreSame(painted.Material, Ghost().GetComponent<MeshRenderer>().sharedMaterial);
            Release();
        }

        [UnityTest]
        public IEnumerator Panel_TooExpensive_IsDimWithABarAndShakes()
        {
            yield return LoadShop();
            Money().TrySpend(30, MoneyReason.Restock);
            StandAtTheComputer();
            Click(PanelButton("_decorTab"));
            Run(0.5f);

            PanelCellView cell = CellOf(Stool);
            Assert.AreEqual(0.45f, cell.Icon.color.a, Tolerance);
            Assert.AreEqual(1f, cell.Name.alpha, Tolerance, "The name can still be read");
            Assert.IsFalse(cell.Shadow.activeSelf);
            Assert.IsTrue(cell.Bar.activeSelf);
            Assert.AreEqual(0.5f, cell.BarFill.localScale.x, Tolerance, "30 of 60");
            Assert.AreEqual("60k", cell.Price.text);

            int money = Money().Balance;
            Tap(cell);
            Assert.AreEqual(money, Money().Balance);
            Assert.IsEmpty(LayoutOf().Tray);
            float most = 0f;
            for (int i = 0; i < 5; i++)
            {
                _step();
                most = Mathf.Max(most, Mathf.Abs(cell.Body.anchoredPosition.x));
            }

            Assert.Greater(most, 1f);
            Run(0.3f);
            Assert.AreEqual(0f, cell.Body.anchoredPosition.x, Tolerance);
        }

        [UnityTest]
        public IEnumerator Panel_Goods_OrdersABoxAndCountsTheDoor()
        {
            yield return LoadShop();
            StandAtTheComputer();
            Run(0.5f);
            var counter = View<PanelView, TMP_Text>("_panelView", "_counterText");
            int used = Read<Ordering>("_ordering").UsedDoorSlots;
            Assert.AreEqual($"{used}/6", counter.text);

            Tap(CellOf("good_soda"));
            _step();

            Assert.AreEqual($"{used + 1}/6", counter.text);
        }

        // The panel lies over the touch surface, the rest of the screen does not.
        [UnityTest]
        public IEnumerator Panel_Open_TakesTheTouchesOfItsPartOnly()
        {
            yield return LoadShop();
            ScreenRect safe = Read<ScreenMetrics>("_screenMetrics").SafeAreaPixels;
            float width = safe.Max.X - safe.Min.X, middle = (safe.Min.Y + safe.Max.Y) / 2f;
            var left = new Vector2(safe.Min.X + width * 0.2f, middle);
            var right = new Vector2(safe.Min.X + width * 0.7f, middle);
            string surface = Object.FindAnyObjectByType<TouchSurface>().name;
            _step();
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(surface, TopAt(left).name);
            Assert.AreEqual(surface, TopAt(right).name);

            // A canvas takes touches from the first frame that has drawn it.
            StandAtTheComputer();
            Run(0.5f);
            yield return null;
            yield return null;
            Assert.AreEqual(surface, TopAt(left).name, "The joystick still works there");
            GameObject top = TopAt(right);
            Assert.IsTrue(top.transform.IsChildOf(View<PanelView, Canvas>("_panelView", "_canvas").transform), top.name);

            // From the moment it closes, not from the moment it is gone.
            Panel().Close();
            _step();
            Assert.IsTrue(View<PanelView, Canvas>("_panelView", "_canvas").enabled);
            Assert.AreEqual(surface, TopAt(right).name);
        }

        [UnityTest]
        public IEnumerator Panel_ClosedHalfwayUp_GoesDownFromWhereItIs()
        {
            yield return LoadShop();
            var panel = View<PanelView, RectTransform>("_panelView", "_panel");
            Run(0.1f);
            typeof(Shopkeeper).GetProperty("Position").SetValue(
                Read<Shopkeeper>("_shopkeeper"), Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Exclude)
                    .Single(marker => marker.Kind == SpotKind.Computer).Center);
            for (int i = 0; i < 100 && Panel().OpenAmount < 0.3f; i++) _step();
            Assert.AreEqual(PanelState.Opening, Panel().State);
            float before = panel.anchoredPosition.y;

            Panel().Close();
            Method(Root(), "UpdateViews")();
            Assert.AreEqual(before, panel.anchoredPosition.y, 1f);
            _step();
            Assert.Less(panel.anchoredPosition.y, before);
            Run(1f);
            Assert.AreEqual(PanelState.Closed, Panel().State);
        }

        [UnityTest]
        public IEnumerator Piece_Selected_ShowsButtonsThatTurnAndStow()
        {
            yield return LoadShop();
            AddAndPlace(Rug, Free);
            Mode().TryEnter();
            Run(0.6f);
            Assert.IsFalse(Button("_rotate").activeSelf);

            TapScreen(CellPixels(Free));
            _step();
            Assert.AreEqual(LayoutOf().Placed[0].Id, Mode().SelectedId);
            Assert.IsTrue(Button("_rotate").activeSelf);
            Assert.IsTrue(Button("_stow").activeSelf);
            Assert.IsTrue(Part("_outline").activeInHierarchy);

            Click(Screen(), "_rotate");
            Run(0.4f);
            Assert.AreEqual(Facing.Deg90, LayoutOf().Placed[0].Facing);
            Assert.AreEqual(90f, Pieces().Single().eulerAngles.y, 0.01f);

            Click(Screen(), "_stow");
            _step();
            Assert.IsEmpty(LayoutOf().Placed);
            Assert.IsEmpty(Pieces());
            Assert.IsFalse(Button("_stow").activeSelf);
            Assert.IsFalse(Part("_outline").activeInHierarchy);
            Assert.AreEqual(1, FlyingPictures().Length, "Into the tray");
            Run(0.5f);
            Assert.IsEmpty(FlyingPictures());
            Assert.AreEqual(1, Slots().Length);
        }

        [UnityTest]
        public IEnumerator Piece_DroppedOnARedCell_FliesBack()
        {
            yield return LoadShop();
            AddAndPlace(Stool, Free);
            Mode().TryEnter();
            Run(0.6f);
            Vector3 home = Pieces().Single().position;

            // The place where customers stand at a shelf.
            var taken = new Cell(6, 9);
            Assert.IsFalse(LayoutOf().IsValid(Stool, taken, Facing.Deg0));
            Drag(CellPixels(Free), taken);
            Assert.IsTrue(Mode().Preview.IsVisible);
            Assert.IsFalse(Mode().Preview.IsValid);
            Assert.IsEmpty(Pieces(), "Only the lifted one is seen");
            Assert.AreEqual(View<DecorGridView, Sprite>("_decorGridView", "_striped"), ColoredCells()[0].sprite);
            Assert.Greater(ColoredCells()[0].color.r, ColoredCells()[0].color.g);
            Release();
            Transform piece = Pieces().Single();
            Assert.Greater(Vector3.Distance(home, piece.position), 0.3f, "On its way");
            Run(0.4f);

            Assert.Less(Vector3.Distance(home, piece.position), Tolerance);
            Assert.AreEqual(Free, LayoutOf().Placed.Single().Origin);
        }

        [UnityTest]
        public IEnumerator Tray_TwoOfAKind_ShareASlotWithANumber()
        {
            yield return LoadShop();
            foreach (string id in new[] { Stool, Rug, Stool }) LayoutOf().AddToTray(id, 60);
            _step();
            Assert.AreEqual("3", Dot().GetComponentInChildren<TMP_Text>().text);
            AssertTheNumberFitsTheDot();
            for (int i = 0; i < 7; i++) LayoutOf().AddToTray(Rug, 60);
            _step();
            Assert.AreEqual("9+", Dot().GetComponentInChildren<TMP_Text>().text);
            AssertTheNumberFitsTheDot();
            Mode().TryEnter();
            Run(0.6f);

            TraySlot[] slots = Slots();
            Assert.AreEqual(2, slots.Length);
            Assert.AreEqual("×2", slots[0].Count.text);
            Assert.AreEqual("×8", slots[1].Count.text);
            Assert.Less(slots[0].transform.position.x, slots[1].transform.position.x);
        }

        // ADR-0006, section 10.
        [UnityTest]
        public IEnumerator BackKey_LeavesTheDecorateModeFirst_ThenThePanel()
        {
            using (var input = new FakeInput())
            {
                yield return LoadShop();
                Mode().TryEnter();
                PressEscape(input);
                Assert.IsFalse(Mode().IsActive);

                StandAtTheComputer();
                Assert.IsTrue(Panel().IsOpen);
                PressEscape(input);
                Assert.IsFalse(Panel().IsOpen);

                PressEscape(input);
                Assert.IsFalse(Mode().IsActive);
                Assert.IsFalse(Panel().IsOpen);
            }
        }

        // ADR-0002: a drag and the panel do not wait for the player to come back.
        [UnityTest]
        public IEnumerator Background_WhileDragging_PutsThePieceBack()
        {
            yield return LoadShop();
            AddAndPlace(Stool, Free);
            Mode().TryEnter();
            Run(0.6f);
            Drag(CellPixels(Free), new Cell(8, 6));
            Assert.IsTrue(Mode().Preview.IsDragging);
            Assert.IsFalse(Field<Button>(Read<DecorUiView>("_decorUiView"), "_exit").interactable);

            Method(Root(), "EnterBackground")();
            Assert.IsFalse(Mode().Preview.IsDragging);
            Method(Root(), "LeaveBackground")();
            Read<FingerCapture>("_finger").Forget();
            Run(0.4f);

            Assert.IsTrue(Mode().IsActive);
            Assert.AreEqual(Free, LayoutOf().Placed.Single().Origin);
            Assert.AreEqual(1, Pieces().Length);

            // Android may end the game now. Nothing but the file is left.
            yield return SceneManager.UnloadSceneAsync(ShopScene);
            yield return LoadShop();
            Assert.IsFalse(Mode().IsActive);
            Assert.AreEqual(Free, LayoutOf().Placed.Single().Origin);
            Assert.IsEmpty(LayoutOf().Tray);
        }

        [UnityTest]
        public IEnumerator Background_WithThePanelOpen_ClosesIt()
        {
            yield return LoadShop();
            StandAtTheComputer();
            Assert.IsTrue(Panel().IsOpen);
            Method(Root(), "EnterBackground")();
            Assert.IsFalse(Panel().IsOpen);
            Method(Root(), "LeaveBackground")();
        }

        [UnityTest]
        public IEnumerator Decorate_WithThePanelOpen_ClosesItForGood()
        {
            yield return LoadShop();
            StandAtTheComputer();
            Assert.IsTrue(Panel().IsOpen);
            Click(Read<HudView>("_hudView"), "_decorate");
            Assert.IsTrue(Mode().IsActive);
            Assert.IsFalse(Panel().IsOpen);
            Run(0.6f);

            Click(Screen(), "_exit");
            Run(2f);
            Assert.IsFalse(Mode().IsActive);
            Assert.AreEqual(PanelState.Closed, Panel().State);
        }

        // The button goes to its corner while the piece is on its way.
        [UnityTest]
        public IEnumerator Flight_PanelClosesOnTheWay_EndsAtTheNewPlaceOfTheButton()
        {
            yield return LoadShop();
            Money().Add(200, MoneyReason.Sale);
            StandAtTheComputer();
            Click(PanelButton("_decorTab"));
            Run(0.5f);
            HudView hud = Read<HudView>("_hudView");
            NVector2 before = hud.ButtonPixels;
            Tap(CellOf(Stool));
            _step();
            Panel().Close();
            Vector3 last = default;
            for (_step(); FlyingPictures().Length > 0; _step()) last = FlyingPictures()[0].transform.position;

            var end = new NVector2(last.x, last.y);
            float way = NVector2.Distance(before, hud.ButtonPixels);
            Assert.Greater(way, 0f);
            Assert.Less(NVector2.Distance(end, hud.ButtonPixels), way * 0.3f);
        }

        [UnityTest]
        public IEnumerator PanelCell_EachReason_HasItsOwnPicture()
        {
            yield return LoadShop();
            StandAtTheComputer();
            Click(PanelButton("_decorTab"));
            var shop = new FakeShop();
            typeof(ComputerPanel).GetField("_shop", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(Panel(), shop);
            Image reason = CellOf(Stool).Reason;

            shop.Answer = DecorBuyResult.WouldStrand;
            _step();
            Assert.IsTrue(reason.gameObject.activeSelf);
            Assert.AreEqual(View<PanelView, Sprite>("_panelView", "_boxReason"), reason.sprite);

            shop.Answer = DecorBuyResult.TooManyOwned;
            _step();
            Assert.IsTrue(reason.gameObject.activeSelf);
            Assert.AreEqual(View<PanelView, Sprite>("_panelView", "_trayReason"), reason.sprite);

            foreach (DecorBuyResult result in new[] { DecorBuyResult.NotEnoughMoney, DecorBuyResult.Ok })
            {
                shop.Answer = result;
                _step();
                Assert.IsFalse(reason.gameObject.activeSelf);
                Assert.AreEqual(result == DecorBuyResult.NotEnoughMoney, CellOf(Stool).Bar.activeSelf);
            }
        }

        [UnityTest]
        public IEnumerator Piece_ThatCannotTurn_ShowsOnlyTheStowButton()
        {
            yield return LoadShop();
            Assert.IsTrue(Catalog().TryGetDecor(Stool, out DecorDef stool));
            typeof(DecorDef).GetField("<CanRotate>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(stool, false);
            AddAndPlace(Stool, Free);
            Mode().TryEnter();
            Run(0.6f);
            TapScreen(CellPixels(Free));
            _step();
            Assert.IsTrue(Button("_stow").activeSelf);
            Assert.IsFalse(Button("_rotate").activeSelf);
        }

        [UnityTest]
        public IEnumerator Stool_OnARug_StandsOnTopOfIt()
        {
            yield return LoadShop();
            AddAndPlace(Stool, Free);
            _step();
            Assert.AreEqual(0f, Pieces().Single().position.y, Tolerance);
            AddAndPlace(Rug, Free);
            _step();
            float top = Pieces().Select(piece => piece.GetComponent<MeshFilter>())
                .Single(mesh => mesh.sharedMesh.name.Contains("rug")).sharedMesh.bounds.max.y;
            Assert.AreEqual(top, Pieces().Max(piece => piece.position.y), Tolerance);
            Assert.AreEqual(0f, Pieces().Min(piece => piece.position.y), Tolerance);
            Assert.Greater(top, 0.01f);

            Mode().TryEnter();
            Run(0.6f);
            Assert.IsTrue(LayoutOf().AddToTray(Stool, 60).Ok);
            DragFromTray(0, new Cell(Free.X + 1, Free.Z));
            Assert.Greater(ColoredCells().Single().transform.position.y, top, "Seen over the rug");
        }

        // The edge of the button moves away under the finger, and the touch still counts.
        [UnityTest]
        public IEnumerator Button_PressedAtItsEdge_StaysUnderTheFinger()
        {
            yield return LoadShop();
            _step();
            yield return null;
            yield return null;
            var button = View<HudView, Button>("_hudView", "_decorate");
            PressSquash squash = button.GetComponentInChildren<PressSquash>();
            var corners = new Vector3[4];
            squash.GetComponentInChildren<Graphic>().rectTransform.GetWorldCorners(corners);
            var edge = new Vector2(Mathf.Lerp(corners[0].x, corners[2].x, 0.015f), (corners[0].y + corners[2].y) / 2f);
            Assert.IsTrue(TopAt(edge).transform.IsChildOf(button.transform));
            squash.OnPointerDown(new PointerEventData(EventSystem.current));
            Assert.Less(squash.transform.localScale.x, 1f);
            Assert.IsTrue(TopAt(edge).transform.IsChildOf(button.transform));
        }

        // The buttons take the touch before the shop behind them does.
        [UnityTest]
        public IEnumerator SelectionButtons_AreInFrontOfTheShop()
        {
            yield return LoadShop();
            AddAndPlace(Stool, Free);
            Mode().TryEnter();
            Run(0.6f);
            TapScreen(CellPixels(Free));
            _step();
            yield return null;
            yield return null;
            foreach (string field in new[] { "_stow", "_rotate", "_exit" })
            {
                Transform button = Button(field).transform;
                GameObject top = TopAt(button.position);
                Assert.IsTrue(top.transform.IsChildOf(button), $"{field}: {top.name}");
            }
        }

        [UnityTest]
        public IEnumerator Money_IsShownInEveryMode()
        {
            yield return LoadShop();
            var money = View<HudView, TMP_Text>("_hudView", "_money");
            _step();
            Assert.AreEqual("60k", money.text);
            Money().Add(1200, MoneyReason.Sale);
            Run(0.6f);
            Assert.AreEqual("1,2tr", money.text);

            Mode().TryEnter();
            Run(0.6f);
            Assert.IsTrue(money.gameObject.activeInHierarchy);
            Assert.IsFalse(View<HudView, Button>("_hudView", "_decorate").gameObject.activeSelf);
        }

        // ADR-0001: nothing here may allocate in a frame in which nothing new happens.
        [UnityTest]
        public IEnumerator Frame_WithDecorAndOpenScreens_AllocatesNothing()
        {
            yield return LoadShop();
            KeepCustomersAway(Root());
            AddAndPlace(Stool, Free);
            AddAndPlace(Rug, new Cell(9, 6));
            LayoutOf().AddToTray(Stool, 60);
            Run(1f);
            Assert.That(() => _step(), Is.Not.AllocatingGCMemory(), "Playing");

            StandAtTheComputer();
            Click(PanelButton("_decorTab"));
            Run(1f);
            Assert.That(() => _step(), Is.Not.AllocatingGCMemory(), "Panel");

            Panel().Close();
            Mode().TryEnter();
            Run(1f);
            TapScreen(CellPixels(Free));
            Run(1f);
            Assert.That(() => _step(), Is.Not.AllocatingGCMemory(), "Decorating");

            DragFromTray(0, new Cell(7, 7));
            Run(1f);
            Assert.That(() => _step(), Is.Not.AllocatingGCMemory(), "Dragging");
        }

        private void AddAndPlace(string decorId, Cell cell)
        {
            Assert.IsTrue(LayoutOf().AddToTray(decorId, 60).Ok);
            Assert.IsTrue(LayoutOf().PlaceFromTray(LayoutOf().Tray.Count - 1, cell, Facing.Deg0).Ok);
        }

        private void StandAtTheComputer()
        {
            Walk(new NVector2(1.5f, 0.4f));
            Walk(Object.FindObjectsByType<SpotMarker>(FindObjectsInactive.Exclude)
                .Single(marker => marker.Kind == SpotKind.Computer).Center);
        }

        private void Walk(NVector2 to)
        {
            typeof(Shopkeeper).GetProperty("Position").SetValue(Read<Shopkeeper>("_shopkeeper"), to);
            Run(2f);
        }

        private void Run(float seconds)
        {
            for (float time = 0f; time < seconds; time += Frame) _step();
        }

        private NVector2 CellPixels(Cell cell) =>
            Read<CameraView>("_cameraView").FloorToScreen(LayoutOf().CellCenter(cell), 0.05f);

        // The piece is held above the finger.
        private NVector2 FingerFor(Cell cell) => Read<CameraView>("_cameraView").FloorToScreen(LayoutOf().CellCenter(cell), 0f)
            - new NVector2(0f, 56f * Read<ScreenMetrics>("_screenMetrics").PixelsPerDp);

        private void DragFromTray(int slot, Cell to) =>
            Drag(Read<DecorScreenLayout>("_decorScreenLayout").SlotCenter(slot, 0f), to);

        // Up first: sideways would scroll the tray.
        private void Drag(NVector2 from, Cell to)
        {
            var finger = Read<FingerCapture>("_finger");
            Assert.IsTrue(finger.TryPress(++_touchId, from));
            _step();
            finger.Move(_touchId, from + new NVector2(0f, 40f * Read<ScreenMetrics>("_screenMetrics").PixelsPerDp));
            _step();
            finger.Move(_touchId, FingerFor(to));
            _step();
        }

        private void Release()
        {
            var finger = Read<FingerCapture>("_finger");
            finger.Release(_touchId, finger.Position, false);
            _step();
        }

        private void TapScreen(NVector2 pixels)
        {
            Assert.IsTrue(Read<FingerCapture>("_finger").TryPress(++_touchId, pixels));
            _step();
            Release();
        }

        private void PressEscape(FakeInput input)
        {
            input.HoldKeys(Key.Escape);
            InputSystem.Update();
            input.HoldKeys();
            InputSystem.Update();
            _step();
        }

        private sealed class FakeShop : IDecorShop
        {
            public DecorBuyResult Answer { get; set; }

            public event Action<string> DecorBought { add { } remove { } }

            public DecorBuyResult CanBuy(string decorId) => Answer;

            public DecorBuyResult TryBuy(string decorId) => Answer;
        }

        private static GameObject TopAt(Vector2 pixels)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = pixels }, hits);
            Assert.IsNotEmpty(hits);
            return hits[0].gameObject;
        }

        private static void Click(Button button)
        {
            Assert.IsTrue(button.IsActive() && button.IsInteractable(), button.name);
            button.onClick.Invoke();
        }

        private static void Click(GameView view, string field) => Click(Field<Button>(view, field));

        private static void Tap(PanelCellView cell)
        {
            var touch = new PointerEventData(EventSystem.current);
            cell.OnPointerDown(touch);
            cell.OnPointerClick(touch);
        }

        private static Button PanelButton(string field) => View<PanelView, Button>("_panelView", field);

        private static PanelCellView CellOf(string id) => Read<PanelView>("_panelView")
            .GetComponentsInChildren<PanelCellView>(true).Single(cell => cell.name == id);

        private static DecorUiView Screen() => Read<DecorUiView>("_decorUiView");

        private static GameObject Button(string field) => Field<Button>(Screen(), field).gameObject;

        private static TraySlot[] Slots() => Screen().GetComponentsInChildren<TraySlot>(false)
            .OrderBy(slot => slot.transform.position.x).ToArray();

        private static void AssertTheNumberFitsTheDot()
        {
            float wide = Dot().GetComponentInChildren<TMP_Text>().preferredWidth;
            Assert.LessOrEqual(wide + 4f, ((RectTransform)Dot().transform).rect.width);
        }

        private static GameObject Dot() => View<HudView, GameObject>("_hudView", "_dot");

        private static Image[] FlyingPictures() => View<FlyView, Image[]>("_flyView", "_pictures")
            .Where(picture => picture.enabled).ToArray();

        private static GameObject Part(string field) => View<DecorView, MeshFilter>("_decorView", field).gameObject;

        private static GameObject Ghost() => Part("_ghost");

        private static GameObject Lines() => View<DecorGridView, MeshFilter>("_decorGridView", "_lines").gameObject;

        private static SpriteRenderer[] ColoredCells() => View<DecorGridView, SpriteRenderer[]>("_decorGridView", "_cells")
            .Where(cell => cell.gameObject.activeInHierarchy).ToArray();

        private static Transform[] Pieces() => Read<DecorView>("_decorView").GetComponentsInChildren<Transform>(false)
            .Where(part => part.name == "Piece").ToArray();

        private static ComputerPanel Panel() => Read<ComputerPanel>("_panel");

        private static DecorateMode Mode() => Read<DecorateMode>("_decorateMode");

        private static ShopLayout LayoutOf() => Read<ShopLayout>("_layout");

        private static IItemCatalog Catalog() => (IItemCatalog)typeof(GameRoot)
            .GetProperty("Catalog", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static IWallet Money() => (IWallet)typeof(GameRoot)
            .GetProperty("Wallet", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private IEnumerator LoadShop()
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;
            GameRoot root = Root();

            // The buttons of this view are for testing on a phone and are not in the game that players get.
            Object.FindAnyObjectByType<SaveTestView>()?.gameObject.SetActive(false);

            // From now on only the test moves the game.
            root.enabled = false;
            var time = Read<RealTimeCounter>("_realTime");
            Action tick = Method(root, "Tick"), views = Method(root, "UpdateViews");
            _step = () =>
            {
                time.Advance(Frame);
                tick();
                views();
            };
        }

        private static GameRoot Root() => GameObject.Find("GameRoot").GetComponent<GameRoot>();

        private static TPart View<TView, TPart>(string view, string field) where TView : GameView =>
            Field<TPart>(Read<TView>(view), field);

        private static T Field<T>(GameView view, string field) => (T)view.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);

        private static T Read<T>(string field) => (T)typeof(GameRoot)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Root());

        private static Action Method(GameRoot root, string name) => (Action)Delegate.CreateDelegate(
            typeof(Action), root, typeof(GameRoot).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic));
    }
}
