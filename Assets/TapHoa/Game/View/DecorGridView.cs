using System;
using System.Collections.Generic;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using UnityEngine;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The grid on the floor while decorating, and the green or red cells under a dragged piece. Rules:
    /// design/gdd/decorate-mode.md, Visual/Audio Requirements. Main thread only.
    /// </summary>
    /// <example><code>gridView.Bind(layout, decorateMode, catalog, realTime, tuning);</code></example>
    public sealed class DecorGridView : GameView
    {
        // Metres. 1 dp is about 0.02 m in the middle of the shop.
        private const float LineWidth = 0.02f;
        private const float LineHeight = 0.012f;
        // Over a rug, which is up to 0.04 m thick.
        private const float CellHeight = 0.045f;

        private static readonly Color LineColor = new Color(0.29f, 0.188f, 0.141f);
        private static readonly Color FreeColor = new Color(0.357f, 0.82f, 0.478f);
        private static readonly Color TakenColor = new Color(0.898f, 0.325f, 0.294f);

        [SerializeField, Tooltip("Gets the lines. Its material shows vertex colours.")]
        private MeshFilter _lines;

        [SerializeField, Tooltip("One picture for each cell of the biggest piece, flat on the floor and 1 m wide at scale 1.")]
        private SpriteRenderer[] _cells = Array.Empty<SpriteRenderer>();

        [SerializeField, Tooltip("A white square.")]
        private Sprite _plain;

        [SerializeField, Tooltip("A white square with diagonal strokes, for people who see no red.")]
        private Sprite _striped;

        private readonly List<Color> _colors = new List<Color>();

        private IShopLayoutRead _layout;
        private IDecorateMode _mode;
        private IItemCatalog _catalog;
        private IRealTime _time;
        private ITuned<DecorateTuning> _tuning;
        private Mesh _mesh;
        private float _shown;
        private float _alpha = -1f;

        /// <summary>True when no part is missing.</summary>
        public bool HasAllParts => _lines != null && _plain != null && _striped != null
            && Array.TrueForAll(_cells, cell => cell != null);

        /// <summary>Cells that can be coloured at the same time.</summary>
        public int CellCount => _cells.Length;

        /// <summary>Connects the view and builds the lines for the map of the shop.</summary>
        public void Bind(
            IShopLayoutRead layout, IDecorateMode mode, IItemCatalog catalog, IRealTime time,
            ITuned<DecorateTuning> tuning)
        {
            _layout = layout;
            _mode = mode;
            _catalog = catalog;
            _time = time;
            _tuning = tuning;
            BuildLines();
            _layout.MapChanged += OnMapChanged;
            _lines.gameObject.SetActive(false);
            foreach (SpriteRenderer cell in _cells) cell.gameObject.SetActive(false);
        }

        /// <inheritdoc/>
        public override void Unbind()
        {
            if (_layout == null) return;

            _layout.MapChanged -= OnMapChanged;
            _layout = null;

            // Unity does not free a mesh that a script made.
            if (_mesh != null) Destroy(_mesh);
        }

        /// <summary>Draws the grid. Call it once per frame.</summary>
        public void LateTick()
        {
            DecorateTuning tuning = _tuning.Value;
            float step = tuning.UiTime <= 0f ? 1f : _time.RealDelta / tuning.UiTime;
            _shown = Mathf.MoveTowards(_shown, _mode.IsActive ? 1f : 0f, step);
            UiParts.Show(_lines.gameObject, _shown > 0f);
            if (_shown > 0f) SetAlpha(_shown * (_mode.Preview.IsDragging ? tuning.GridDragAlpha : tuning.GridAlpha));
            DrawCells(_mode.Preview, tuning.TintAlpha);
        }

        private void DrawCells(DragPreview ghost, float alpha)
        {
            int count = 0;
            if (ghost.IsVisible && _catalog.TryGetDecor(ghost.DecorId, out DecorDef decor))
            {
                (int width, int depth) = DecorFootprint.Size(decor, ghost.Facing);
                Color color = ghost.IsValid ? FreeColor : TakenColor;
                color.a = alpha;
                for (int i = 0; i < width * depth && count < _cells.Length; i++)
                {
                    // A big piece may hang over the edge of the map.
                    var cell = new Cell(ghost.Origin.X + i % width, ghost.Origin.Z + i / width);
                    if (_layout.KindAt(cell) == CellKind.Outside) continue;

                    SpriteRenderer picture = _cells[count++];
                    picture.sprite = ghost.IsValid ? _plain : _striped;
                    picture.color = color;
                    picture.transform.position = FloorSpace.ToUnity(_layout.CellCenter(cell), CellHeight);
                    picture.transform.localScale = Vector3.one * ShopMap.CellSize;
                }
            }

            for (int i = 0; i < _cells.Length; i++) UiParts.Show(_cells[i].gameObject, i < count);
        }

        private void SetAlpha(float alpha)
        {
            if (alpha == _alpha) return;

            _alpha = alpha;
            Color color = LineColor;
            color.a = alpha;
            for (int i = 0; i < _colors.Count; i++) _colors[i] = color;
            _mesh.SetColors(_colors);
        }

        private void OnMapChanged(MapChangedInfo info) => BuildLines();

        // A line on each side of each cell that decor may stand on.
        private void BuildLines()
        {
            var points = new List<Vector3>();
            var corners = new List<int>();
            for (int z = 0; z <= _layout.Depth; z++)
            {
                for (int x = 0; x <= _layout.Width; x++)
                {
                    Vector3 corner = FloorSpace.ToUnity(
                        _layout.CellCenter(default) + new System.Numerics.Vector2(x - 0.5f, z - 0.5f) * ShopMap.CellSize,
                        LineHeight);
                    if (IsOpen(x, z) || IsOpen(x, z - 1)) AddLine(points, corners, corner, Vector3.right, Vector3.forward);
                    if (IsOpen(x, z) || IsOpen(x - 1, z)) AddLine(points, corners, corner, Vector3.forward, Vector3.right);
                }
            }

            if (_mesh == null) _mesh = new Mesh { name = "Decor grid", hideFlags = HideFlags.DontSave };
            _mesh.Clear();
            _mesh.SetVertices(points);
            _mesh.SetTriangles(corners, 0);
            _lines.sharedMesh = _mesh;
            _colors.Clear();
            for (int i = 0; i < points.Count; i++) _colors.Add(LineColor);
            _alpha = -1f;
        }

        private bool IsOpen(int x, int z)
        {
            CellKind kind = _layout.KindAt(new Cell(x, z));
            return kind == CellKind.Floor || kind == CellKind.Alley;
        }

        private static void AddLine(
            List<Vector3> points, List<int> corners, Vector3 start, Vector3 along, Vector3 across)
        {
            int first = points.Count;
            Vector3 half = across * (LineWidth / 2f);
            Vector3 end = start + along * ShopMap.CellSize;
            points.Add(start - half);
            points.Add(start + half);
            points.Add(end - half);
            points.Add(end + half);

            // Seen from above for both directions: the material draws both sides.
            corners.AddRange(new[] { first, first + 1, first + 2, first + 1, first + 3, first + 2 });
        }
    }
}
