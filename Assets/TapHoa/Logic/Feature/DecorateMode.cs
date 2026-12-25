using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Feature
{
    /// <summary>
    /// Turns the finger into taps, drags and scrolling, and changes the shop with them. Runs on real time, because the
    /// game clock stands still. Rules: design/gdd/decorate-mode.md; ADR-0006, section 4. Main thread only.
    /// </summary>
    /// <example><code>
    /// mode.TryEnter();
    /// mode.Tick(); // every frame, before the shopkeeper
    /// mode.Exit();
    /// </code></example>
    public sealed class DecorateMode : IDecorateMode
    {
        private const float DegreesPerRadian = 180f / MathF.PI;

        private readonly IDragInput _input;
        private readonly DecorScreenLayout _screenLayout;
        private readonly IDecorScreen _decorScreen;
        private readonly IScreenMetrics _screen;
        private readonly ICameraView _camera;
        private readonly ICameraRig _rig;
        private readonly IShopLayoutRead _layout;
        private readonly IShopLayoutEdit _edit;
        private readonly DecorSession _session;
        private readonly IGamePause _pause;
        private readonly IComputerPanel _panel;
        private readonly IItemCatalog _catalog;
        private readonly ISaveService _saves;
        private readonly IRealTime _time;
        private readonly ITuned<DecorateTuning> _tuning;
        private readonly ITuned<SharedTuning> _shared;
        private readonly DecorResale _resale;
        private readonly ILog _log;
        private readonly List<DecorHitArea> _areas = new List<DecorHitArea>();
        private readonly List<TrayGroup> _slots = new List<TrayGroup>();

        private Gesture _gesture;
        private string _pressedDecorId;
        private int _pressedId;
        private double _pressedAt;

        // Its own copy: the input already knows the next finger when this one ends.
        private Vector2 _pressPosition;
        private float _scrollStart;

        private int _seenPresses;
        private int _seenReleases;
        private bool _wasHeld;
        private Vector2 _screenSize;

        /// <summary>Creates the mode, switched off.</summary>
        public DecorateMode(
            IDragInput input, DecorScreenLayout screenLayout, IDecorScreen decorScreen, IScreenMetrics screen,
            ICameraView camera, ICameraRig rig, IShopLayoutRead layout, IShopLayoutEdit edit, DecorSession session,
            IGamePause pause, IComputerPanel panel, IItemCatalog catalog, ISaveService saves, IRealTime time,
            ITuned<DecorateTuning> tuning, ITuned<SharedTuning> shared, DecorResale resale, ILog log)
        {
            _input = input;
            _screenLayout = screenLayout;
            _decorScreen = decorScreen;
            _screen = screen;
            _camera = camera;
            _rig = rig;
            _layout = layout;
            _edit = edit;
            _session = session;
            _pause = pause;
            _panel = panel;
            _catalog = catalog;
            _saves = saves;
            _time = time;
            _tuning = tuning;
            _shared = shared;
            _resale = resale;
            _log = log;
        }

        // What the finger that is down may still become, or is.
        private enum Gesture : byte
        {
            None,
            PressedSlot,
            PressedPiece,
            PressedFloor,
            DragFromTray,
            DragPiece,
            Scroll,
        }

        /// <inheritdoc/>
        public bool IsActive => _session.IsActive;

        /// <inheritdoc/>
        public DragPreview Preview { get; private set; }

        /// <inheritdoc/>
        public int SellPrice =>
            Preview.IsDragging && Preview.PlacedId == 0 ? _resale.PriceOf(Preview.DecorId) : 0;

        /// <inheritdoc/>
        public int SelectedId { get; private set; }

        /// <inheritdoc/>
        public float TrayScroll { get; private set; }

        /// <inheritdoc/>
        public event Action<string> ItemLifted;

        /// <inheritdoc/>
        public event Action<DecorDroppedInfo> DecorDropped;

        /// <inheritdoc/>
        public event Action<DropRejectedInfo> DropRejected;

        /// <inheritdoc/>
        public event Action<RotateInfo> Rotated;

        /// <inheritdoc/>
        public event Action<string> DecorPutAway;

        /// <inheritdoc/>
        public event Action<DecorSoldInfo> DecorSold;

        /// <inheritdoc/>
        public bool TryEnter()
        {
            if (IsActive || !_saves.IsLoaded) return false;

            _panel.Close();
            _pause.AddPause(PauseReason.Decor);
            SelectedId = 0;
            TrayScroll = 0f;
            ForgetTheFinger();
            _session.Enter();
            return true;
        }

        /// <inheritdoc/>
        public void Exit()
        {
            if (!IsActive) return;

            CancelDrag();
            SelectedId = 0;
            _saves.RequestSave(SaveReason.DecorExit);
            _session.Exit();
            _pause.RemovePause(PauseReason.Decor);
        }

        /// <inheritdoc/>
        public void CancelDrag()
        {
            Preview = default;
            _gesture = Gesture.None;
        }

        /// <inheritdoc/>
        public void RotateSelected()
        {
            if (SelectedId == 0 || Preview.IsDragging || !TryFind(SelectedId, out PlacedDecor piece)) return;
            if (!_catalog.TryGetDecor(piece.DecorId, out DecorDef decor) || !decor.CanRotate) return;

            _gesture = Gesture.None;
            LayoutResult result = _edit.Rotate(piece.Id);
            if (result.Ok) _saves.RequestSave(SaveReason.DecorEdit);
            Rotated?.Invoke(new RotateInfo(piece.DecorId, piece.Id, !result.Ok));
        }

        /// <inheritdoc/>
        public void StowSelected()
        {
            if (SelectedId == 0 || Preview.IsDragging || !TryFind(SelectedId, out PlacedDecor piece)) return;

            _gesture = Gesture.None;
            Stow(piece.Id, piece.DecorId);
        }

        /// <summary>Reads the finger. Call it once per frame, before the shopkeeper.</summary>
        public void Tick()
        {
            // A finger that came down before the camera arrived counts for nothing until it is up.
            if (!IsActive || !_rig.IsSettled)
            {
                ForgetTheFinger();
                return;
            }

            // The piece would jump to another cell under a finger that did not move.
            if (Preview.IsDragging && _screen.SizePixels != _screenSize) CancelDrag();

            ReadFinger();
            _seenPresses = _input.PressCount;
            _seenReleases = _input.ReleaseCount;
            _wasHeld = _input.IsHeld;
        }

        // Several fingers may come and go within one frame. Only the last one is looked at then.
        private void ReadFinger()
        {
            int presses = _input.PressCount - _seenPresses;
            bool hasReleased = _input.ReleaseCount != _seenReleases;
            if (presses == 0)
            {
                if (_wasHeld && hasReleased) End();
                else if (_input.IsHeld) Follow(_input.Position, _input.Zone);
                return;
            }

            // The end that is known belongs to the old finger only when the new one is still down.
            if (_wasHeld && presses == 1 && _input.IsHeld) End();
            else CancelDrag();

            Begin();
            if (_input.IsHeld) Follow(_input.Position, _input.Zone);
            else End();
        }

        private void Begin()
        {
            _pressedAt = _time.RealTime;
            _pressPosition = _input.PressPosition;
            _pressedDecorId = null;
            _pressedId = 0;
            switch (_input.PressZone)
            {
                case DragZone.Tray:
                    _pressedDecorId = _input.PressTrayDecorId;
                    _gesture = Gesture.PressedSlot;
                    break;
                case DragZone.Floor:
                    _decorScreen.FillHitAreas(_areas);
                    _pressedId = DecorPicker.Pick(
                        _areas, _pressPosition, _tuning.Value.MinTouch * _screen.PixelsPerDp);
                    _gesture = _pressedId == 0 ? Gesture.PressedFloor : Gesture.PressedPiece;
                    break;
                default:
                    _gesture = Gesture.None;
                    break;
            }
        }

        private void Follow(Vector2 position, DragZone zone)
        {
            Vector2 way = position - _pressPosition;
            if (_gesture <= Gesture.PressedFloor && _gesture != Gesture.None
                && way.Length() > _shared.Value.DragThreshold * _screen.PixelsPerDp)
            {
                StartMoving(way);
            }

            if (_gesture == Gesture.Scroll)
            {
                TrayGroups.Build(_layout.Tray, _slots);
                TrayScroll = Math.Clamp(
                    _scrollStart - way.X / _screen.PixelsPerDp, 0f, _screenLayout.MaxScroll(_slots.Count));
            }
            else if (Preview.IsDragging)
            {
                MoveGhost(position, zone);
            }
        }

        private void StartMoving(Vector2 way)
        {
            switch (_gesture)
            {
                case Gesture.PressedSlot when _pressedDecorId != null && IsUpward(way):
                    SelectedId = 0;
                    Lift(Gesture.DragFromTray, _pressedDecorId, 0, Facing.Deg0);
                    break;
                case Gesture.PressedSlot:
                    _gesture = Gesture.Scroll;
                    _scrollStart = TrayScroll;
                    break;
                case Gesture.PressedPiece when TryFind(_pressedId, out PlacedDecor piece):
                    if (SelectedId != piece.Id) SelectedId = 0;
                    Lift(Gesture.DragPiece, piece.DecorId, piece.Id, piece.Facing);
                    break;
                default:
                    _gesture = Gesture.None;
                    break;
            }
        }

        private bool IsUpward(Vector2 way) =>
            MathF.Atan2(MathF.Abs(way.X), way.Y) * DegreesPerRadian <= _tuning.Value.TakeAngle;

        private void Lift(Gesture gesture, string decorId, int placedId, Facing facing)
        {
            _gesture = gesture;
            _screenSize = _screen.SizePixels;
            Preview = new DragPreview(decorId, placedId, default, facing, false, false, false);
            ItemLifted?.Invoke(decorId);
        }

        // The finger decides about the tray, the point above it about the cell.
        private void MoveGhost(Vector2 finger, DragZone zone)
        {
            Vector2 above = finger + new Vector2(0f, _tuning.Value.FingerOffset * _screen.PixelsPerDp);
            Cell cell = default;
            bool isVisible = false;
            if (zone == DragZone.Floor && _camera.TryScreenToFloor(above, out Vector2 floor))
            {
                cell = _layout.WorldToCell(floor);
                isVisible = _layout.KindAt(cell) != CellKind.Outside;
            }

            // Over the junk collector there is no floor to look at.
            DragPreview old = Preview;
            bool isOverSell = SellPrice > 0 && _screenLayout.Sell.Contains(finger);
            isVisible &= !isOverSell;
            Preview = new DragPreview(
                old.DecorId, old.PlacedId, cell, old.Facing, isVisible,
                isVisible && _layout.IsValid(old.DecorId, cell, old.Facing, old.PlacedId), zone == DragZone.Tray,
                isOverSell);
        }

        private void End()
        {
            if (_input.LastReleaseCancelled)
            {
                CancelDrag();
                return;
            }

            // A quick finger may have gone all the way since the last frame.
            Follow(_input.LastReleasePosition, _input.LastReleaseZone);
            Gesture gesture = _gesture;
            _gesture = Gesture.None;
            if (Preview.IsDragging)
            {
                DragPreview ghost = Preview;
                Preview = default;
                Drop(ghost);
            }
            else if (_time.RealTime - _pressedAt <= _tuning.Value.TapMaxTime)
            {
                if (gesture == Gesture.PressedPiece) SelectedId = _pressedId;
                if (gesture == Gesture.PressedFloor) SelectedId = 0;
            }
        }

        private void Drop(DragPreview ghost)
        {
            bool isFromTray = ghost.PlacedId == 0;
            if (ghost.IsOverSell && _resale.TrySell(ghost.DecorId, out int amount))
            {
                KeepScrollInside();
                _saves.RequestSave(SaveReason.DecorEdit);
                DecorSold?.Invoke(new DecorSoldInfo(ghost.DecorId, amount));
                return;
            }

            if (ghost.IsOverTray && !isFromTray)
            {
                Stow(ghost.PlacedId, ghost.DecorId);
                return;
            }

            LayoutResult result = default;
            bool isDone = ghost.IsValid;
            if (isDone)
            {
                result = isFromTray
                    ? _edit.PlaceFromTray(FirstInTray(ghost.DecorId), ghost.Origin, ghost.Facing)
                    : _edit.Move(ghost.PlacedId, ghost.Origin, ghost.Facing);
                isDone = result.Ok;
                if (!isDone) _log.Error($"Decorate: {ghost.DecorId} refused on a green cell: {result.Fail}");
            }

            if (!isDone)
            {
                SelectedId = 0;
                DropRejected?.Invoke(new DropRejectedInfo(ghost.DecorId, ghost.PlacedId));
                return;
            }

            KeepScrollInside();
            _saves.RequestSave(SaveReason.DecorEdit);
            DecorDropped?.Invoke(new DecorDroppedInfo(
                ghost.DecorId, isFromTray ? result.PlacedId : ghost.PlacedId, isFromTray));
        }

        // The row may be shorter by a slot now.
        private void KeepScrollInside()
        {
            TrayGroups.Build(_layout.Tray, _slots);
            TrayScroll = Math.Min(TrayScroll, _screenLayout.MaxScroll(_slots.Count));
        }

        private void Stow(int placedId, string decorId)
        {
            SelectedId = 0;
            LayoutResult result = _edit.Stow(placedId);
            if (!result.Ok)
            {
                _log.Error($"Decorate: {decorId} refused by the tray: {result.Fail}");
                return;
            }

            _saves.RequestSave(SaveReason.DecorEdit);
            DecorPutAway?.Invoke(decorId);
        }

        private int FirstInTray(string decorId)
        {
            for (int i = 0; i < _layout.Tray.Count; i++)
            {
                if (_layout.Tray[i].DecorId == decorId) return i;
            }

            return -1;
        }

        private bool TryFind(int placedId, out PlacedDecor piece)
        {
            for (int i = 0; i < _layout.Placed.Count; i++)
            {
                piece = _layout.Placed[i];
                if (piece.Id == placedId) return true;
            }

            piece = default;
            return false;
        }

        private void ForgetTheFinger()
        {
            CancelDrag();
            _seenPresses = _input.PressCount;
            _seenReleases = _input.ReleaseCount;
            _wasHeld = _input.IsHeld;
        }
    }
}
