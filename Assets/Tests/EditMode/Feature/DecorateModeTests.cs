using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>decorate-mode stories 001 and 002: coming and going, taps, drags, the tray, turning and putting away.</summary>
    public class DecorateModeTests
    {
        private const string Stool = LayoutRig.Stool;

        private DecorRig _rig;
        private ShopLayout _shop;

        [SetUp]
        public void SetUp()
        {
            _rig = new DecorRig();
            _shop = _rig.Layout.Layout;
        }

        [TearDown]
        public void NoErrors() => CollectionAssert.IsEmpty(_rig.Log.Errors);

        // Coming and going

        [Test]
        public void TryEnter_FromTheGame_ClosesThePanelThenStopsTheClockThenStarts()
        {
            Assert.IsTrue(_rig.Mode.TryEnter());

            Assert.AreEqual("panel closed, pause Decor, entered", _rig.TakeEvents());
            Assert.IsTrue(_rig.Mode.IsActive);
            Assert.IsFalse(_rig.Mode.TryEnter());
            Assert.AreEqual("", _rig.TakeEvents());
        }

        [Test]
        public void TryEnter_WhileLoading_DoesNothing()
        {
            _rig = new DecorRig(isLoaded: false);

            Assert.IsFalse(_rig.Mode.TryEnter());
            Assert.AreEqual("", _rig.TakeEvents());
        }

        [Test]
        public void Exit_FromTheMode_SavesOnceThenLetsTheClockRun()
        {
            _rig.Start();
            _rig.Mode.Exit();
            _rig.Mode.Exit();

            Assert.AreEqual("exited, unpause Decor after 1 saves", _rig.TakeEvents());
            CollectionAssert.AreEqual(new[] { SaveReason.DecorExit }, _rig.Saves.Requests);
        }

        [Test]
        public void Exit_DuringADrag_LeavesThePieceWhereItWas()
        {
            int id = Put(2, 4);
            _rig.Start();
            _rig.Hold(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));
            Assert.IsTrue(_rig.Mode.Preview.IsValid);
            _rig.TakeEvents();

            _rig.Mode.Exit();
            _rig.Up(_rig.FingerFor(5, 5));
            _rig.Tick();

            Assert.AreEqual("exited, unpause Decor after 1 saves", _rig.TakeEvents());
            Assert.AreEqual(new Cell(2, 4), _rig.Layout.Piece(id).Origin);
            Assert.AreEqual(1, _rig.Saves.Requests.Count);
            Assert.IsFalse(_rig.Mode.Preview.IsDragging);
        }

        [Test]
        public void TryEnter_AgainAfterASelection_StartsWithNothingSelected()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            Assert.AreNotEqual(0, _rig.Mode.SelectedId);

            _rig.Mode.Exit();
            Assert.AreEqual(0, _rig.Mode.SelectedId);
        }

        [Test]
        public void TryEnter_AgainAfterScrolling_ShowsTheStartOfTheTray()
        {
            FillTray();
            _rig.Screen.SizePixels = new Vector2(400f, 360f) * DecorRig.PixelsPerDp;
            _rig.Start();
            _rig.Drag(new Vector2(300f, 60f), new Vector2(260f, 64f));
            Assert.Greater(_rig.Mode.TrayScroll, 0f);

            _rig.Mode.Exit();
            _rig.Mode.TryEnter();
            Assert.AreEqual(0f, _rig.Mode.TrayScroll);
        }

        [Test]
        public void RotateSelected_FiveQuickTaps_TurnFiveTimes()
        {
            int id = Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            for (int i = 0; i < 5; i++) _rig.Mode.RotateSelected();

            Assert.AreEqual(Facing.Deg90, _rig.Layout.Piece(id).Facing);
            Assert.AreEqual(5, _rig.Saves.Requests.Count);
        }

        // The camera is still on its way

        [Test]
        public void Tick_FingerThatCameDownTooEarly_CountsForNothingUntilItIsUp()
        {
            Put(2, 4);
            _rig.IsSettled = false;
            _rig.Mode.TryEnter();
            _rig.TakeEvents();
            _rig.Hold(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));

            _rig.IsSettled = true;
            _rig.Tick();
            _rig.MoveTo(_rig.FingerFor(6, 5));
            _rig.Tick();
            _rig.Up(_rig.FingerFor(6, 5));
            _rig.Tick();
            Assert.AreEqual("", _rig.TakeEvents());

            _rig.Drag(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));
            Assert.AreEqual("lifted stool, move (5, 5) Deg0, dropped stool from floor", _rig.TakeEvents());
        }

        [Test]
        public void Tick_FingerThatWasDownBeforeTheMode_CountsForNothing()
        {
            Put(2, 4);
            _rig.Down(_rig.CellAt(2, 4));
            _rig.Start();
            _rig.MoveTo(_rig.FingerFor(5, 5));
            _rig.Tick();
            _rig.Up(_rig.FingerFor(5, 5));
            _rig.Tick();

            Assert.AreEqual("", _rig.TakeEvents());
        }

        [Test]
        public void Tick_WhenTheModeIsOff_SeesNoFinger()
        {
            Put(2, 4);
            _rig.TakeEvents();
            _rig.Drag(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));
            _rig.Tap(_rig.CellAt(2, 4));

            Assert.AreEqual("", _rig.TakeEvents());
            Assert.AreEqual(0, _rig.Mode.SelectedId);
        }

        // From the tray

        [Test]
        public void Drag_FromTheTrayToAGreenCell_PlacesTheFirstOfItsKind()
        {
            _shop.AddToTray(LayoutRig.Bench, 40);
            _shop.AddToTray(Stool, 60);
            _shop.AddToTray(Stool, 50);
            _rig.Start();

            _rig.Drag(_rig.Slot(1), _rig.FingerFor(5, 5));

            Assert.AreEqual("lifted stool, place stool (5, 5) Deg0 paid 60, dropped stool from tray", _rig.TakeEvents());
            CollectionAssert.AreEqual(new[] { 40, 50 }, _shop.Tray.Select(item => item.PricePaid));
            CollectionAssert.AreEqual(new[] { SaveReason.DecorEdit }, _rig.Saves.Requests);
        }

        [TestCase(4, 3)]
        [TestCase(14, 8)]
        public void Drag_FromTheTrayToARedCell_LeavesItInTheTray(int x, int z)
        {
            _shop.AddToTray(Stool, 60);
            _rig.Start();
            _rig.HoldFromTray(_rig.FingerFor(x, z));
            bool isInside = _shop.KindAt(new Cell(x, z)) != CellKind.Outside;
            Assert.AreEqual(isInside, _rig.Mode.Preview.IsVisible);
            Assert.IsFalse(_rig.Mode.Preview.IsValid);
            _rig.Up(_rig.FingerFor(x, z));
            _rig.Tick();

            Assert.AreEqual("lifted stool, rejected stool", _rig.TakeEvents());
            Assert.AreEqual(1, _shop.Tray.Count);
            CollectionAssert.IsEmpty(_rig.Saves.Requests);
        }

        // The point over the finger is on a green cell, but the finger is still on the tray.
        [Test]
        public void Drag_FromTheTrayToItsUpperEdge_PlacesNothing()
        {
            _shop.AddToTray(Stool, 60);
            _rig.Start();
            _rig.HoldFromTray(_rig.FingerFor(7, 1));
            Assert.IsTrue(_rig.Mode.Preview.IsOverTray);
            _rig.Up(_rig.FingerFor(7, 1));
            _rig.Tick();

            Assert.AreEqual("lifted stool, rejected stool", _rig.TakeEvents());
            Assert.AreEqual(1, _shop.Tray.Count);
        }

        [Test]
        public void Drag_FromTheTrayAndBack_IsNoDrop()
        {
            _shop.AddToTray(Stool, 60);
            _rig.Start();
            _rig.Hold(_rig.Slot(0), _rig.FingerFor(5, 5));
            _rig.MoveTo(new Vector2(300f, 60f));
            _rig.Tick();
            Assert.IsTrue(_rig.Mode.Preview.IsOverTray);
            Assert.IsFalse(_rig.Mode.Preview.IsVisible);
            _rig.Up(new Vector2(300f, 60f));
            _rig.Tick();

            Assert.AreEqual("lifted stool, rejected stool", _rig.TakeEvents());
            Assert.AreEqual(1, _shop.Tray.Count);
        }

        // Straight up is 0 degrees. The way must be over 12 dp.
        [TestCase(8f, 10f, true)]
        [TestCase(-8f, 10f, true)]
        [TestCase(10f, 8f, false)]
        [TestCase(9f, 9f, true)]
        [TestCase(0f, -14f, false)]
        [TestCase(0f, 12.5f, true)]
        public void Drag_OnASlot_TakesAPieceOnlyWhenItGoesUp(float x, float y, bool isTaken)
        {
            _shop.AddToTray(Stool, 60);
            _rig.Start();
            Vector2 from = _rig.Slot(0);
            _rig.Hold(from, from + new Vector2(x, y));

            Assert.AreEqual(isTaken, _rig.Mode.Preview.IsDragging);
            Assert.AreEqual(isTaken ? "lifted stool" : "", _rig.TakeEvents());
        }

        [Test]
        public void Drag_OnTheTrayBesideTheSlots_NeverTakesAPiece()
        {
            _shop.AddToTray(Stool, 60);
            _rig.Start();
            _rig.Hold(new Vector2(300f, 60f), _rig.FingerFor(5, 5));

            Assert.IsFalse(_rig.Mode.Preview.IsDragging);
        }

        // Six slots are 6 x 72 + 5 x 12 = 492 dp. On a screen of 400 dp that is 124 more than the 368 between the margins.
        [TestCase(640f, 0f, 0f)]
        [TestCase(400f, 50f, 124f)]
        public void Drag_Sideways_ScrollsAsFarAsNeeded(float screenWidth, float scroll, float most)
        {
            FillTray();
            _rig.Screen.SizePixels = new Vector2(screenWidth, 360f) * DecorRig.PixelsPerDp;
            _rig.Start();
            _rig.Hold(new Vector2(300f, 60f), new Vector2(250f, 60f));
            Assert.AreEqual(scroll, _rig.Mode.TrayScroll, 0.001f);

            _rig.MoveTo(new Vector2(-300f, 60f));
            _rig.Tick();
            Assert.AreEqual(most, _rig.Mode.TrayScroll, 0.001f);
            _rig.MoveTo(new Vector2(500f, 60f));
            _rig.Tick();
            Assert.AreEqual(0f, _rig.Mode.TrayScroll);
        }

        [Test]
        public void Scroll_OnANarrowScreen_MovesTheSlotsAndKeepsTheSelection()
        {
            int id = Put(2, 4);
            FillTray();
            _rig.Screen.SizePixels = new Vector2(400f, 360f) * DecorRig.PixelsPerDp;
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            Vector2 before = _rig.Slot(1);
            Assert.AreEqual(492f - 368f, _rig.Places.MaxScroll(6), 0.01f);

            _rig.Drag(new Vector2(300f, 60f), new Vector2(260f, 64f));
            Assert.AreEqual(before.X - 40f, _rig.Slot(1).X, 0.01f);
            Assert.AreEqual(id, _rig.Mode.SelectedId);

            // The next one goes on from there, and the slot under the finger is the one that was scrolled there.
            _rig.Drag(new Vector2(300f, 60f), new Vector2(290f, 50f));
            Assert.AreEqual(before.X - 50f, _rig.Slot(1).X, 0.01f);
            _rig.TakeEvents();
            _rig.Hold(_rig.Slot(1), _rig.FingerFor(5, 5));
            Assert.AreEqual("lifted lamp", _rig.TakeEvents());
        }

        [Test]
        public void Drop_OfTheLastOfItsKind_PullsAScrolledRowBack()
        {
            FillTray();
            _rig.Screen.SizePixels = new Vector2(400f, 360f) * DecorRig.PixelsPerDp;
            _rig.Start();
            _rig.Drag(new Vector2(300f, 60f), new Vector2(20f, 60f));
            Assert.AreEqual(124f, _rig.Mode.TrayScroll, 0.01f);

            _rig.Drag(_rig.Slot(5), _rig.FingerFor(12, 5));
            Assert.AreEqual(5, _shop.Tray.Count);
            Assert.AreEqual(40f, _rig.Mode.TrayScroll, 0.01f);
        }

        // A placed piece

        [Test]
        public void Drag_APieceToAGreenCell_MovesItAndKeepsItsTurn()
        {
            int id = Put(2, 4, Facing.Deg270);
            _rig.Start();
            _rig.Drag(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));

            Assert.AreEqual("lifted stool, move (5, 5) Deg270, dropped stool from floor", _rig.TakeEvents());
            Assert.AreEqual(new Cell(5, 5), _rig.Layout.Piece(id).Origin);
            CollectionAssert.AreEqual(new[] { SaveReason.DecorEdit }, _rig.Saves.Requests);
        }

        [Test]
        public void Drag_APieceToARedCell_LeavesItWhereItWas()
        {
            int id = Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Drag(_rig.CellAt(2, 4), _rig.FingerFor(4, 3));

            Assert.AreEqual("lifted stool, rejected stool", _rig.TakeEvents());
            Assert.AreEqual(new Cell(2, 4), _rig.Layout.Piece(id).Origin);
            Assert.AreEqual(0, _rig.Mode.SelectedId);
            CollectionAssert.IsEmpty(_rig.Saves.Requests);
        }

        // The point over the finger is on a green cell, but the finger is on the tray.
        [Test]
        public void Drag_APieceToTheTray_PutsItAway()
        {
            Put(2, 4);
            _rig.Start();
            Assert.IsTrue(_shop.IsValid(Stool, new Cell(7, 1), Facing.Deg0));
            Vector2 finger = _rig.FingerFor(7, 1);
            _rig.Hold(_rig.CellAt(2, 4), finger);
            DragPreview ghost = _rig.Mode.Preview;
            Assert.IsTrue(ghost.IsOverTray);
            Assert.IsFalse(ghost.IsVisible);
            Assert.IsFalse(ghost.IsValid);
            _rig.Up(finger);
            _rig.Tick();

            Assert.AreEqual("lifted stool, stow stool, put away stool", _rig.TakeEvents());
            CollectionAssert.AreEqual(new[] { SaveReason.DecorEdit }, _rig.Saves.Requests);
        }

        [Test]
        public void Drag_OntoTheExitButton_IsNoDrop()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Drag(_rig.CellAt(2, 4), new Vector2(588f, 308f));

            Assert.AreEqual("lifted stool, rejected stool", _rig.TakeEvents());
        }

        [Test]
        public void Press_OnTheExitButton_StartsNothing()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Drag(new Vector2(588f, 308f), _rig.FingerFor(5, 5));
            _rig.Tap(new Vector2(588f, 308f));

            Assert.AreEqual("", _rig.TakeEvents());
            Assert.AreNotEqual(0, _rig.Mode.SelectedId);
        }

        [Test]
        public void Preview_DuringADrag_IsUnderThePointOverTheFinger()
        {
            int id = Put(2, 4, Facing.Deg90);
            _rig.Start();
            _rig.Hold(_rig.CellAt(2, 4), _rig.FingerFor(5, 5) + new Vector2(14f, 12f));

            DragPreview ghost = _rig.Mode.Preview;
            Assert.AreEqual(Stool, ghost.DecorId);
            Assert.AreEqual(id, ghost.PlacedId);
            Assert.AreEqual(new Cell(5, 5), ghost.Origin);
            Assert.AreEqual(Facing.Deg90, ghost.Facing);
            Assert.IsTrue(ghost.IsVisible && ghost.IsValid);

            _rig.MoveTo(_rig.FingerFor(4, 3));
            _rig.Tick();
            Assert.AreEqual(new Cell(4, 3), _rig.Mode.Preview.Origin);
            Assert.IsTrue(_rig.Mode.Preview.IsVisible);
            Assert.IsFalse(_rig.Mode.Preview.IsValid);
        }

        // Its own cells are free for it.
        [Test]
        public void Drag_ABigPieceByOneCell_IsGreen()
        {
            _rig.Layout.Put(LayoutRig.Rug, 4, 4);
            _rig.Start();
            _rig.Drag(_rig.CellAt(4, 4), _rig.FingerFor(5, 4));

            Assert.AreEqual("lifted rug, move (5, 4) Deg0, dropped rug from floor", _rig.TakeEvents());
        }

        // Tap or drag

        [TestCase(8f, 0.2, true)]
        [TestCase(12f, 0.2, true)]
        [TestCase(8f, 0.34, true)]
        [TestCase(8f, 0.36, false)]
        public void Release_NearAndSoon_Selects(float way, double seconds, bool isSelected)
        {
            int id = Put(2, 4);
            _rig.Start();
            Vector2 from = _rig.CellAt(2, 4);
            _rig.Down(from);
            _rig.Tick();
            _rig.Up(from + new Vector2(way, 0f));
            _rig.Tick(seconds);

            Assert.AreEqual(isSelected ? id : 0, _rig.Mode.SelectedId);
            Assert.AreEqual("", _rig.TakeEvents());
        }

        [Test]
        public void Move_Over12Dp_IsADragForGood()
        {
            int id = Put(2, 4);
            _rig.Start();
            Vector2 from = _rig.CellAt(2, 4);
            _rig.Hold(from, from + new Vector2(14f, 0f));
            Assert.AreEqual("lifted stool", _rig.TakeEvents());

            _rig.MoveTo(from);
            _rig.Tick();
            Assert.IsTrue(_rig.Mode.Preview.IsDragging);
            Assert.AreEqual(id, _rig.Mode.Preview.PlacedId);
        }

        [Test]
        public void Tap_ARugWithAStoolOnIt_SelectsTheStool()
        {
            _rig.Layout.Put(LayoutRig.Rug, 4, 4);
            int stool = Put(4, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(4, 4));

            Assert.AreEqual(stool, _rig.Mode.SelectedId);
        }

        // The frames of two neighbours are 48 dp wide, so they overlap by 18.
        [Test]
        public void Tap_BetweenTwoPieces_SelectsTheNearer()
        {
            int left = Put(4, 4);
            int right = Put(5, 4);
            _rig.Start();
            float middle = (_rig.CellAt(4, 4).X + _rig.CellAt(5, 4).X) / 2f;

            _rig.Tap(new Vector2(middle + 2f, _rig.CellAt(4, 4).Y));
            Assert.AreEqual(right, _rig.Mode.SelectedId);
            _rig.Tap(new Vector2(middle - 2f, _rig.CellAt(4, 4).Y));
            Assert.AreEqual(left, _rig.Mode.SelectedId);
        }

        [Test]
        public void Tap_TheEmptyFloor_SelectsNothing()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Tap(_rig.CellAt(9, 5));

            Assert.AreEqual(0, _rig.Mode.SelectedId);
        }

        [Test]
        public void Drag_OverTheEmptyFloor_KeepsTheSelection()
        {
            int id = Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Drag(_rig.CellAt(9, 5), _rig.CellAt(6, 5));

            Assert.AreEqual(id, _rig.Mode.SelectedId);
            Assert.AreEqual("", _rig.TakeEvents());
        }

        [Test]
        public void Drag_TheSelectedPiece_KeepsItSelected()
        {
            int id = Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Drag(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));

            Assert.AreEqual(id, _rig.Mode.SelectedId);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Drag_SomethingElse_SelectsNothing(bool isFromTray)
        {
            Put(2, 4);
            Put(9, 5);
            _shop.AddToTray(Stool, 60);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Hold(isFromTray ? _rig.Slot(0) : _rig.CellAt(9, 5), _rig.FingerFor(5, 5));

            Assert.AreEqual(0, _rig.Mode.SelectedId);
        }

        // What takes a finger away

        [Test]
        public void Release_Cancelled_NeitherDropsNorSelects()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Hold(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));
            _rig.Up(_rig.FingerFor(5, 5), isCancelled: true);
            _rig.Tick();
            Assert.AreEqual("lifted stool", _rig.TakeEvents());
            Assert.IsFalse(_rig.Mode.Preview.IsDragging);

            _rig.Down(_rig.CellAt(2, 4));
            _rig.Tick();
            _rig.Finger.Forget();
            _rig.Tick();
            Assert.AreEqual(0, _rig.Mode.SelectedId);
        }

        [Test]
        public void CancelDrag_WhileTheFingerIsDown_WaitsForTheNextFinger()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Hold(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));
            _rig.Mode.CancelDrag();
            _rig.TakeEvents();
            _rig.MoveTo(_rig.FingerFor(6, 5));
            _rig.Tick();
            _rig.Up(_rig.FingerFor(6, 5));
            _rig.Tick();

            Assert.AreEqual("", _rig.TakeEvents());
        }

        [Test]
        public void Tick_ScreenOfAnotherSize_CancelsTheDrag()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Hold(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));
            _rig.Screen.SizePixels += new Vector2(10f, 0f);
            _rig.Tick();

            Assert.IsFalse(_rig.Mode.Preview.IsDragging);
        }

        // Fingers within one frame

        [Test]
        public void Tick_TapWithinOneFrame_Selects()
        {
            int id = Put(2, 4);
            _rig.Start();
            _rig.Down(_rig.CellAt(2, 4));
            _rig.Up(_rig.CellAt(2, 4));
            _rig.Tick();

            Assert.AreEqual(id, _rig.Mode.SelectedId);
        }

        [Test]
        public void Tick_WholeDragWithinOneFrame_Drops()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Down(_rig.CellAt(2, 4));
            _rig.Up(_rig.FingerFor(5, 5));
            _rig.Tick();

            Assert.AreEqual("lifted stool, move (5, 5) Deg0, dropped stool from floor", _rig.TakeEvents());
        }

        [Test]
        public void Tick_DropAndANewFingerWithinOneFrame_DoesBoth()
        {
            Put(2, 4);
            int other = Put(9, 5);
            _rig.Start();
            _rig.Hold(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));
            _rig.Up(_rig.FingerFor(5, 5));
            _rig.Down(_rig.CellAt(9, 5), pointer: 2);
            _rig.Tick();
            Assert.AreEqual("lifted stool, move (5, 5) Deg0, dropped stool from floor", _rig.TakeEvents());

            _rig.Up(_rig.CellAt(9, 5), pointer: 2);
            _rig.Tick();
            Assert.AreEqual(other, _rig.Mode.SelectedId);
        }

        // The way between two fingers is not a drag of the first one.
        [Test]
        public void Tick_TapAndANewFingerFarAwayWithinOneFrame_MovesNothing()
        {
            int tapped = Put(2, 4);
            Put(9, 5);
            _rig.Start();
            _rig.Down(_rig.CellAt(2, 4));
            _rig.Tick();
            _rig.Up(_rig.CellAt(2, 4));
            _rig.Down(_rig.CellAt(9, 5), pointer: 2);
            _rig.Tick();
            Assert.AreEqual("", _rig.TakeEvents());
            Assert.AreEqual(tapped, _rig.Mode.SelectedId);
        }

        [Test]
        public void Tick_TwoFingersWithinOneFrame_OnlyTheLastCounts()
        {
            Put(2, 4);
            int other = Put(9, 5);
            _rig.Start();
            _rig.Down(_rig.CellAt(2, 4));
            _rig.Up(_rig.FingerFor(5, 5));
            _rig.Down(_rig.CellAt(9, 5), pointer: 2);
            _rig.Up(_rig.CellAt(9, 5), pointer: 2);
            _rig.Tick();

            Assert.AreEqual("", _rig.TakeEvents());
            Assert.AreEqual(other, _rig.Mode.SelectedId);
        }

        // The buttons

        [Test]
        public void RotateSelected_WithRoom_Turns()
        {
            int id = Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Mode.RotateSelected();

            Assert.AreEqual("turn to Deg90, turned", _rig.TakeEvents());
            Assert.AreEqual(id, _rig.Mode.SelectedId);
            CollectionAssert.AreEqual(new[] { SaveReason.DecorEdit }, _rig.Saves.Requests);
        }

        [Test]
        public void RotateSelected_WithoutRoom_SaysSoAndStays()
        {
            (Cell cell, bool isFound) = FindTightCell();
            Assert.IsTrue(isFound);
            int id = _rig.Layout.Put(LayoutRig.Bench, cell.X, cell.Z);
            _rig.Start();
            _rig.Tap(_rig.CellAt(cell.X, cell.Z));
            Assert.AreEqual(id, _rig.Mode.SelectedId);
            _rig.Mode.RotateSelected();

            Assert.AreEqual("turn rejected", _rig.TakeEvents());
            Assert.AreEqual(Facing.Deg0, _rig.Layout.Piece(id).Facing);
            Assert.AreEqual(id, _rig.Mode.SelectedId);
            CollectionAssert.IsEmpty(_rig.Saves.Requests);
        }

        [Test]
        public void RotateSelected_APieceThatCannotTurn_DoesNothing()
        {
            _rig.Layout.Put(LayoutRig.Lamp, 2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Mode.RotateSelected();

            Assert.AreEqual("", _rig.TakeEvents());
        }

        [Test]
        public void StowSelected_PutsThePieceInTheTray()
        {
            Put(2, 4);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Mode.StowSelected();

            Assert.AreEqual("stow stool, put away stool", _rig.TakeEvents());
            Assert.AreEqual(0, _rig.Mode.SelectedId);
            CollectionAssert.AreEqual(new[] { SaveReason.DecorEdit }, _rig.Saves.Requests);
        }

        [Test]
        public void Buttons_WithoutASelectionOrDuringADrag_DoNothing()
        {
            int id = Put(2, 4);
            _rig.Start();
            _rig.Mode.RotateSelected();
            _rig.Mode.StowSelected();
            Assert.AreEqual("", _rig.TakeEvents());

            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Hold(_rig.CellAt(2, 4), _rig.FingerFor(5, 5));
            Assert.AreEqual(id, _rig.Mode.SelectedId);
            _rig.TakeEvents();
            _rig.Mode.RotateSelected();
            _rig.Mode.StowSelected();
            Assert.AreEqual("", _rig.TakeEvents());
            Assert.IsTrue(_rig.Mode.Preview.IsDragging);
        }

        [Test]
        public void StowSelected_WhileAFingerIsDownOnAnotherPiece_ForgetsThatFinger()
        {
            Put(2, 4);
            Put(9, 5);
            _rig.Start();
            _rig.Tap(_rig.CellAt(2, 4));
            _rig.Down(_rig.CellAt(9, 5));
            _rig.Tick();
            _rig.Mode.StowSelected();
            _rig.Up(_rig.CellAt(9, 5));
            _rig.Tick();

            Assert.AreEqual(0, _rig.Mode.SelectedId);
        }

        // The junk collector

        private Vector2 JunkCollector => (_rig.Places.Sell.Min + _rig.Places.Sell.Max) / 2f / DecorRig.PixelsPerDp;

        [Test]
        public void Drag_FromTheTrayToTheJunkCollector_SellsForHalf()
        {
            _shop.AddToTray(Stool, 80);
            _rig.Wallet.SetNewGame();
            _rig.Wallet.SetDecorSpent(80);
            _rig.Start();

            _rig.HoldFromTray(JunkCollector);
            Assert.AreEqual(40, _rig.Mode.SellPrice);
            Assert.IsTrue(_rig.Mode.Preview.IsOverSell);
            Assert.IsFalse(_rig.Mode.Preview.IsVisible);
            _rig.Up(JunkCollector);
            _rig.Tick();

            Assert.AreEqual("lifted stool, sold stool for 40", _rig.TakeEvents());
            Assert.AreEqual(0, _shop.Tray.Count);
            Assert.AreEqual(100, _rig.Wallet.Balance);
            Assert.AreEqual(0, _rig.Wallet.DecorSpent, "the whole price is off, not what came back");
            CollectionAssert.AreEqual(new[] { SaveReason.DecorEdit }, _rig.Saves.Requests);
        }

        [Test]
        public void Drag_APresentToTheJunkCollector_StaysInTheTray()
        {
            _shop.AddToTray(Stool, 0);
            _rig.Start();

            _rig.HoldFromTray(JunkCollector);
            Assert.AreEqual(0, _rig.Mode.SellPrice);
            Assert.IsFalse(_rig.Mode.Preview.IsOverSell);
            _rig.Mode.CancelDrag();

            Assert.AreEqual(1, _shop.Tray.Count);
        }

        [Test]
        public void Drag_APlacedPieceToTheJunkCollector_IsNotSold()
        {
            Put(2, 4);
            _rig.Start();

            _rig.Hold(_rig.CellAt(2, 4), JunkCollector);

            Assert.AreEqual(0, _rig.Mode.SellPrice);
            Assert.IsFalse(_rig.Mode.Preview.IsOverSell);
        }

        private int Put(int x, int z, Facing facing = Facing.Deg0) => _rig.Layout.Put(Stool, x, z, facing);

        // Six items, each once.
        private void FillTray()
        {
            string[] ids =
            {
                Stool, LayoutRig.Lamp, LayoutRig.Bench, LayoutRig.Rug, LayoutRig.Mat, LayoutRig.Sign,
            };
            foreach (string id in ids) _shop.AddToTray(id, 60);
        }

        // A bench fits along the depth here, but not across.
        private (Cell Cell, bool IsFound) FindTightCell()
        {
            for (int z = 0; z < _shop.Depth; z++)
            {
                for (int x = 0; x < _shop.Width; x++)
                {
                    var cell = new Cell(x, z);
                    if (_shop.IsValid(LayoutRig.Bench, cell, Facing.Deg0)
                        && !_shop.IsValid(LayoutRig.Bench, cell, Facing.Deg90))
                    {
                        return (cell, true);
                    }
                }
            }

            return (default, false);
        }
    }
}
