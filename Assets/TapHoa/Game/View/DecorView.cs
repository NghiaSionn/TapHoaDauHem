using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Every piece of decor in the shop, the piece under the finger and the outline of the selected one. Also says where
    /// the pieces are on the screen. Rules: design/gdd/decorate-mode.md, Visual/Audio Requirements. Main thread only.
    /// </summary>
    /// <example><code>
    /// decorView.Bind(layout, decorateMode, catalog, visuals, cameraView, realTime, tuning);
    /// decorView.LateTick(); // after the camera
    /// </code></example>
    public sealed class DecorView : GameView, IDecorScreen
    {
        // design/gdd/decorate-mode.md: lands in 0.12 s, gets 8% flatter, and shakes for 0.25 s. The rest is the look of the
        // temporary models, in seconds, metres and degrees.
        private const float LandTime = 0.12f;
        private const float LandSquash = 0.08f;
        private const float BounceTime = 0.15f;
        private const float ShakeTime = 0.25f;
        private const float ShakeAngle = 9f;
        private const float ReturnHeight = 0.4f;
        private const float OutlineWidth = 0.035f;
        // Over a rug and over the coloured cells.
        private const float ShadowHeight = 0.05f;
        private const float ShadowShare = 0.8f;
        private const float QuarterTurn = 90f;

        [SerializeField, Tooltip("One piece, switched off, with its middle on the floor.")]
        private MeshFilter _template;

        [SerializeField, Tooltip("The piece under the finger.")]
        private MeshFilter _ghost;

        [SerializeField, Tooltip("Lies under the piece under the finger, 1 m wide at scale 1.")]
        private Transform _ghostShadow;

        [SerializeField, Tooltip("Drawn around the selected piece.")]
        private MeshFilter _outline;

        private readonly List<Piece> _pieces = new List<Piece>();

        private IShopLayoutRead _layout;
        private IDecorateMode _mode;
        private IItemCatalog _catalog;
        private ItemVisuals _visuals;
        private ICameraView _camera;
        private IRealTime _time;
        private ITuned<DecorateTuning> _tuning;
        private ExtraShelves _extras;
        private bool _isStale;
        private int _selectedId;
        private int _hiddenId;
        private Vector3 _ghostPosition;
        private MeshRenderer _ghostRenderer;
        private Material _clay;
        private Material _ghostClay;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts =>
            _template != null && _ghost != null && _ghostShadow != null && _outline != null;

        /// <summary>Connects the view to the shop and draws what stands in it.</summary>
        public void Bind(
            IShopLayoutRead layout, IDecorateMode mode, IItemCatalog catalog, ItemVisuals visuals, ICameraView cameraView,
            IRealTime time, ITuned<DecorateTuning> tuning, ExtraShelves extras = null)
        {
            _extras = extras;
            _layout = layout;
            _mode = mode;
            _catalog = catalog;
            _visuals = visuals;
            _camera = cameraView;
            _time = time;
            _tuning = tuning;
            if (_ghostRenderer == null)
            {
                _ghostRenderer = _ghost.GetComponent<MeshRenderer>();
                _clay = _template.GetComponent<MeshRenderer>().sharedMaterial;
                _ghostClay = _ghostRenderer.sharedMaterial;
            }

            _template.gameObject.SetActive(false);
            _ghost.gameObject.SetActive(false);
            _ghostShadow.gameObject.SetActive(false);
            _outline.gameObject.SetActive(false);

            _layout.DecorPlaced += OnPlaced;
            _layout.DecorMoved += OnMoved;
            _layout.DecorStowed += OnStowed;
            _mode.DecorDropped += OnDropped;
            _mode.DropRejected += OnDropRejected;
            _mode.Rotated += OnRotated;
            ReadPieces();
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_layout == null) return;

            _layout.DecorPlaced -= OnPlaced;
            _layout.DecorMoved -= OnMoved;
            _layout.DecorStowed -= OnStowed;
            _mode.DecorDropped -= OnDropped;
            _mode.DropRejected -= OnDropRejected;
            _mode.Rotated -= OnRotated;
            _layout = null;
        }

        /// <summary>Draws the pieces. Call it once per frame, after the camera.</summary>
        public void LateTick()
        {
            if (_isStale) ReadPieces();

            DragPreview ghost = _mode.Preview;
            _hiddenId = ghost.PlacedId;
            if (_mode.SelectedId != _selectedId)
            {
                _selectedId = _mode.SelectedId;
                Piece selected = Find(_selectedId);
                if (selected != null) selected.Bounce = new TimedMotion(_time.RealTime, BounceTime);
            }

            for (int i = 0; i < _pieces.Count; i++) Draw(_pieces[i]);
            DrawGhost(ghost);
            DrawOutline();
        }

        /// <inheritdoc/>
        public void FillHitAreas(List<DecorHitArea> into)
        {
            into.Clear();
            for (int i = 0; i < _pieces.Count; i++)
            {
                Piece piece = _pieces[i];
                if (piece.Id == 0) continue;

                ScreenRect frame = FrameOf(piece);
                into.Add(new DecorHitArea(piece.Id, piece.Decor.Layer == DecorLayer.Standing, frame.Min, frame.Max));
            }
        }

        /// <summary>Finds the frame of a piece on the screen, in pixels. False when it is not in the shop.</summary>
        public bool TryGetFrame(int placedId, out ScreenRect frame)
        {
            Piece piece = Find(placedId);
            frame = piece == null ? default : FrameOf(piece);
            return piece != null;
        }

        /// <summary>
        /// Whether the shelves of the player are drawn here, as pieces without goods. Otherwise their own views draw them.
        /// </summary>
        /// <example><code>UiParts.Show(shelfView.gameObject, !_decorView.ShowsShelves);</code></example>
        public bool ShowsShelves => _extras == null || _mode.IsActive || _extras.IsStale;

        /// <summary>Where the piece under the finger was last drawn, in pixels.</summary>
        public NVector2 GhostPixels => _camera.FloorToScreen(FloorSpace.ToFloor(_ghostPosition), _ghostPosition.y);

        private void OnPlaced(DecorPlacedInfo info) => _isStale = true;

        private void OnMoved(DecorMovedInfo info) => _isStale = true;

        private void OnStowed(DecorStowedInfo info) => _isStale = true;

        private void OnDropped(DecorDroppedInfo info)
        {
            ReadPieces();
            Piece piece = Find(info.PlacedId);
            if (piece != null) piece.Land = new TimedMotion(_time.RealTime, LandTime);
        }

        // One from the tray goes back as a picture: DecorUiView.
        private void OnDropRejected(DropRejectedInfo info)
        {
            Piece piece = Find(info.PlacedId);
            if (piece == null) return;

            piece.ReturnFrom = _ghostPosition;
            piece.Return = new TimedMotion(_time.RealTime, _tuning.Value.FlyBackTime);
        }

        private void OnRotated(RotateInfo info)
        {
            Piece piece = Find(info.PlacedId);
            if (piece != null && info.IsRejected) piece.Shake = new TimedMotion(_time.RealTime, ShakeTime);
        }

        private void ReadPieces()
        {
            _isStale = false;
            foreach (Piece piece in _pieces) piece.IsUsed = false;

            for (int i = 0; i < _layout.Placed.Count; i++)
            {
                PlacedDecor placed = _layout.Placed[i];
                if (!_catalog.TryGetDecor(placed.DecorId, out DecorDef decor)) continue;

                Piece piece = Find(placed.Id) ?? Create(placed.Id, decor);
                piece.IsUsed = true;
                piece.IsChanged = true;
                piece.Position = PlaceOf(decor, placed.Origin, placed.Facing);
                piece.Yaw = (int)placed.Facing * QuarterTurn;
            }

            foreach (Piece piece in _pieces)
            {
                if (piece.IsUsed) continue;

                piece.Id = 0;
                UiParts.Show(piece.Root.gameObject, false);
            }
        }

        // A stool stands on the rug, not in it: design/gdd/shop-layout.md, Visual/Audio Requirements.
        private Vector3 PlaceOf(DecorDef decor, Cell origin, Facing facing)
        {
            float height = 0f;
            (int width, int depth) = DecorFootprint.Size(decor, facing);
            for (int i = 0; decor.Layer == DecorLayer.Standing && i < width * depth; i++)
            {
                int rugId = _layout.PlacedIdAt(new Cell(origin.X + i % width, origin.Z + i / width), DecorLayer.Floor);
                for (int j = 0; rugId != 0 && j < _layout.Placed.Count; j++)
                {
                    if (_layout.Placed[j].Id != rugId) continue;

                    Mesh rug = MeshOf(_layout.Placed[j].DecorId);
                    if (rug != null) height = Mathf.Max(height, rug.bounds.max.y);
                }
            }

            return FloorSpace.ToUnity(DecorFootprint.Center(_layout, decor, origin, facing), height);
        }

        private Piece Find(int placedId)
        {
            if (placedId == 0) return null;

            for (int i = 0; i < _pieces.Count; i++)
            {
                if (_pieces[i].Id == placedId) return _pieces[i];
            }

            return null;
        }

        private Piece Create(int placedId, DecorDef decor)
        {
            Piece piece = _pieces.Find(old => old.Id == 0);
            if (piece == null)
            {
                piece = new Piece(Instantiate(_template, transform));
                _pieces.Add(piece);
            }

            piece.Id = placedId;
            piece.Decor = decor;
            piece.Land = piece.Bounce = piece.Shake = piece.Return = default;
            piece.Filter.sharedMesh = MeshOf(decor.Id);
            piece.Renderer.sharedMaterial = MaterialOf(decor.Id, _clay);
            return piece;
        }

        private Mesh MeshOf(string decorId) =>
            _visuals.TryGetDecor(decorId, out ItemVisuals.DecorVisual visual) ? visual.Model : null;

        private Material MaterialOf(string decorId, Material clay) =>
            _visuals.TryGetDecor(decorId, out ItemVisuals.DecorVisual visual) && visual.Material != null
                ? visual.Material
                : clay;

        private void Draw(Piece piece)
        {
            if (piece.Id == 0) return;

            UiParts.Show(piece.Root.gameObject, piece.Id != _hiddenId && (ShowsShelves || !piece.Decor.IsShelf));
            double now = _time.RealTime;
            bool isMoving = !piece.Land.IsDone(now) || !piece.Bounce.IsDone(now) || !piece.Shake.IsDone(now)
                || !piece.Return.IsDone(now);
            if (!isMoving && !piece.IsChanged) return;

            // Once more after the last motion, to end exactly in its place.
            piece.IsChanged = isMoving;
            DecorateTuning tuning = _tuning.Value;
            float land = piece.Land.Progress(now);
            Vector3 position = piece.Position + Vector3.up * (tuning.GhostLift * (1f - land));
            if (!piece.Return.IsDone(now))
            {
                float back = Ease.Smooth(piece.Return.Progress(now));
                position = Vector3.Lerp(piece.ReturnFrom, piece.Position, back)
                    + Vector3.up * (ReturnHeight * UiParts.Hop(back));
            }

            float flat = piece.Land.IsDone(now) ? 0f : LandSquash * land;
            float grown = tuning.SelectBounce * UiParts.Hop(piece.Bounce.Progress(now));
            float yaw = piece.Yaw + ShakeAngle * UiParts.Shake(piece.Shake.Progress(now));
            piece.Root.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            piece.Root.localScale = new Vector3(1f + grown + flat, 1f + grown - flat, 1f + grown + flat);
        }

        private void DrawGhost(DragPreview ghost)
        {
            UiParts.Show(_ghost.gameObject, ghost.IsVisible);
            UiParts.Show(_ghostShadow.gameObject, ghost.IsVisible);
            if (!ghost.IsVisible || !_catalog.TryGetDecor(ghost.DecorId, out DecorDef decor)) return;

            Vector3 floor = PlaceOf(decor, ghost.Origin, ghost.Facing);
            _ghostPosition = floor + Vector3.up * _tuning.Value.GhostLift;
            _ghost.sharedMesh = MeshOf(ghost.DecorId);
            _ghostRenderer.sharedMaterial = MaterialOf(ghost.DecorId, _ghostClay);
            _ghost.transform.SetPositionAndRotation(
                _ghostPosition, Quaternion.Euler(0f, (int)ghost.Facing * QuarterTurn, 0f));
            _ghostShadow.position = new Vector3(floor.x, ShadowHeight, floor.z);
            _ghostShadow.localScale = Vector3.one * (Mathf.Min(decor.Width, decor.Depth) * ShopMap.CellSize * ShadowShare);
        }

        // The same mesh, a little bigger on each side and drawn from the inside.
        private void DrawOutline()
        {
            Piece piece = Find(_selectedId);
            bool isShown = piece != null && piece.Id != _hiddenId && piece.Filter.sharedMesh != null;
            UiParts.Show(_outline.gameObject, isShown);
            if (!isShown) return;

            Mesh mesh = piece.Filter.sharedMesh;
            _outline.sharedMesh = mesh;
            Vector3 size = mesh.bounds.size;
            var grown = new Vector3(
                1f + 2f * OutlineWidth / Mathf.Max(size.x, OutlineWidth),
                1f + 2f * OutlineWidth / Mathf.Max(size.y, OutlineWidth),
                1f + 2f * OutlineWidth / Mathf.Max(size.z, OutlineWidth));
            Vector3 scale = Vector3.Scale(piece.Root.localScale, grown);
            Quaternion turn = piece.Root.rotation;
            Vector3 middle = mesh.bounds.center;
            Vector3 shift = turn * (Vector3.Scale(middle, piece.Root.localScale) - Vector3.Scale(middle, scale));
            _outline.transform.SetPositionAndRotation(piece.Root.position + shift, turn);
            _outline.transform.localScale = scale;
        }

        // Where the piece rests, not where a bounce has it.
        private ScreenRect FrameOf(Piece piece)
        {
            Bounds bounds = piece.Filter.sharedMesh == null ? default : piece.Filter.sharedMesh.bounds;
            Quaternion turn = Quaternion.Euler(0f, piece.Yaw, 0f);
            var min = new NVector2(float.MaxValue);
            var max = new NVector2(float.MinValue);
            for (int corner = 0; corner < 8; corner++)
            {
                var side = new Vector3((corner & 1) * 2 - 1, (corner >> 1 & 1) * 2 - 1, (corner >> 2) * 2 - 1);
                Vector3 point = piece.Position + turn * (bounds.center + Vector3.Scale(bounds.extents, side));
                NVector2 pixels = _camera.FloorToScreen(FloorSpace.ToFloor(point), point.y);
                min = NVector2.Min(min, pixels);
                max = NVector2.Max(max, pixels);
            }

            return new ScreenRect(min, max);
        }

        private sealed class Piece
        {
            public readonly MeshFilter Filter;
            public readonly MeshRenderer Renderer;
            public readonly Transform Root;

            // 0 for a model that waits for another piece.
            public int Id;
            public DecorDef Decor;
            public Vector3 Position;
            public float Yaw;
            public bool IsUsed;
            public bool IsChanged;
            public TimedMotion Land;
            public TimedMotion Bounce;
            public TimedMotion Shake;
            public TimedMotion Return;
            public Vector3 ReturnFrom;

            public Piece(MeshFilter filter)
            {
                Filter = filter;
                Renderer = filter.GetComponent<MeshRenderer>();
                Root = filter.transform;
                Root.name = "Piece";
            }
        }
    }
}
