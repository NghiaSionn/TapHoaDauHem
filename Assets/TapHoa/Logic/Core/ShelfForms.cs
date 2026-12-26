using System;
using System.Numerics;
using TapHoa.Logic.Foundation;

namespace TapHoa.Logic.Core
{
    /// <summary>Where one unit stands on a shelf, and how it is turned. Metres and degrees.</summary>
    /// <example><code>ShelfPlace place = ShelfForms.PlaceOf(ShelfKind.Freezer, 0, 1.2f, 0.75f);</code></example>
    public readonly struct ShelfPlace
    {
        internal ShelfPlace(Vector3 position, float lean, float turn)
        {
            Position = position;
            Lean = lean;
            Turn = turn;
        }

        /// <summary>x to the right, y up, z to the back, from the middle of the shelf's foot.</summary>
        public Vector3 Position { get; }

        /// <summary>How far the unit leans to the back.</summary>
        public float Lean { get; }

        /// <summary>Which way its front looks. 0 is the front of the shelf, 90 is its left side.</summary>
        public float Turn { get; }
    }

    /// <summary>Where the cup, the flame and the picture of a shelf are, against those of the first shelf.</summary>
    /// <example><code>float higher = ShelfForms.TopOf(ShelfKind.IceBox).Rise;</code></example>
    public readonly struct ShelfTop
    {
        internal ShelfTop(float height, float spread, float back)
        {
            Rise = height - ShelfForms.UsualTop;
            Spread = spread;
            Back = back;
        }

        /// <summary>How much higher this shelf is. Metres, below 0 for a lower one.</summary>
        public float Rise { get; }

        /// <summary>How far the marks are from the middle, 1 as on the first shelf.</summary>
        public float Spread { get; }

        /// <summary>How far they are to the back. Metres.</summary>
        public float Back { get; }
    }

    /// <summary>
    /// The places for the goods on each kind of shelf but the first, which has them from the scene. They are the measures
    /// of the models in Art/Source~/furniture.py: change both together. Rules: design/gdd/shelf-kinds.md. Allocates nothing.
    /// </summary>
    /// <example><code>if (ShelfForms.Has(kind)) place = ShelfForms.PlaceOf(kind, slot, rowWidth, depth);</code></example>
    public static class ShelfForms
    {
        internal const float UsualTop = 1.287f;
        private const float UsualWidth = 1.2f;
        private const float UsualDepth = 0.75f;

        private static readonly Form[] Forms =
        {
            null,

            // The tall cooler. It is narrow, so it is as wide in both sizes.
            new Form(new ShelfTop(1.57f, 0.7f, 0f), true, false,
                new Row(5, 0.28f, -0.2f, 0.8f), new Row(5, 0.585f, -0.2f, 0.8f),
                new Row(4, 0.89f, -0.2f, 0.8f), new Row(4, 1.195f, -0.2f, 0.8f)),

            // The stand of wire.
            new Form(new ShelfTop(1.332f, 0.85f, 0.1f), false, false,
                new Row(6, 0.2f, -0.03f, 1.2f), new Row(6, 0.55f, -0.03f, 1.2f), new Row(6, 0.9f, -0.03f, 1.2f)),

            // The steps for jars.
            new Form(new ShelfTop(1.05f, 1f, 0.285f), false, false,
                new Row(6, 0.24f, -0.24f, 1.2f), new Row(6, 0.46f, -0.04f, 1.2f), new Row(6, 0.68f, 0.16f, 1.2f)),

            // The chest for ice cream.
            new Form(new ShelfTop(0.86f, 1f, 0.285f), false, false,
                new Row(6, 0.515f, -0.27f, 1.14f, 55f), new Row(6, 0.515f, -0.12f, 1.14f, 55f),
                new Row(6, 0.515f, 0.03f, 1.14f, 55f)),

            // The show case for cakes.
            new Form(new ShelfTop(1.242f, 1f, 0.245f), false, false,
                new Row(6, 0.485f, -0.21f, 1.14f, 50f), new Row(6, 0.695f, -0.06f, 1.14f, 50f),
                new Row(6, 0.905f, 0.09f, 1.14f, 50f)),

            // The stall for rice and eggs. A sack stands before the left end of the first row.
            new Form(new ShelfTop(0.848f, 1f, 0.3f), false, false,
                new Row(5, 0.26f, -0.12f, 0.95f, 12f, 0.11f), new Row(6, 0.45f, 0.07f, 1.14f, 12f),
                new Row(7, 0.64f, 0.26f, 1.2f, 6f)),

            // The rack for bottles and heavy bags.
            new Form(new ShelfTop(1.22f, 1f, 0.275f), false, false,
                new Row(6, 0.16f, -0.2f, 1.16f), new Row(6, 0.5f, -0.06f, 1.16f), new Row(6, 0.84f, 0.08f, 1.16f)),

            // The pile of cartons.
            new Form(new ShelfTop(0.75f, 1.05f, 0.24f), false, false,
                new Row(6, 0.15f, -0.25f, 1.2f, 10f), new Row(6, 0.37f, -0.01f, 1.2f, 10f),
                new Row(6, 0.59f, 0.24f, 0.88f, 10f)),

            // The stand that turns. The depth of a row is its radius, and its width is an arc in degrees.
            new Form(new ShelfTop(1.41f, 0.24f, 0f), true, true,
                new Row(6, 0.2f, 0.25f, 220f), new Row(6, 0.6f, 0.25f, 220f), new Row(6, 1f, 0.25f, 220f)),

            // The stall for fruit and greens.
            new Form(new ShelfTop(1.02f, 1f, 0.26f), false, false,
                new Row(6, 0.365f, -0.2f, 1.16f, 8f), new Row(6, 0.585f, 0f, 1.16f, 8f),
                new Row(6, 0.805f, 0.2f, 1.16f, 8f)),
        };

        /// <summary>False for a shelf whose places are those of <see cref="ShelfSlots"/>.</summary>
        /// <example><code>if (!ShelfForms.Has(ShelfKind.Wood)) UseTheScene();</code></example>
        public static bool Has(ShelfKind kind) => (int)kind < Forms.Length && Forms[(int)kind] != null;

        /// <summary>How many units the model has places for. 0 for a kind that is not here.</summary>
        /// <example><code>bool fits = ShelfForms.CapacityOf(kind) &gt;= shelf.Capacity;</code></example>
        public static int CapacityOf(ShelfKind kind)
        {
            int sum = 0;
            if (Has(kind))
            {
                foreach (Row row in Forms[(int)kind].Rows) sum += row.Count;
            }

            return sum;
        }

        /// <summary>Where the marks on top go. Nothing changes for a kind that is not here.</summary>
        /// <example><code>float rise = ShelfForms.TopOf(kind).Rise;</code></example>
        public static ShelfTop TopOf(ShelfKind kind) =>
            Has(kind) ? Forms[(int)kind].Top : new ShelfTop(UsualTop, 1f, 0f);

        /// <summary>The place of a slot. The slots go from left to right, the lowest row first.</summary>
        /// <param name="kind">One that <see cref="Has"/> is true for.</param>
        /// <param name="slot">0 or more, below <see cref="CapacityOf"/>.</param>
        /// <param name="rowWidth">Width of a board of this shelf, in metres.</param>
        /// <param name="depth">From its front to its back, in metres.</param>
        /// <exception cref="ArgumentOutOfRangeException">The kind has no such slot.</exception>
        /// <example><code>ShelfPlace place = ShelfForms.PlaceOf(ShelfKind.Pallet, 7, 1.2f, 0.75f);</code></example>
        public static ShelfPlace PlaceOf(ShelfKind kind, int slot, float rowWidth, float depth)
        {
            if (slot < 0 || slot >= CapacityOf(kind)) throw new ArgumentOutOfRangeException(nameof(slot), slot, kind.ToString());

            Form form = Forms[(int)kind];
            int index = 0;
            while (slot >= form.Rows[index].Count) slot -= form.Rows[index++].Count;

            Row row = form.Rows[index];
            float deep = row.Depth * depth / UsualDepth;
            if (form.IsRound)
            {
                float degrees = row.Width * (slot / (row.Count - 1f) - 0.5f);
                float angle = degrees * MathF.PI / 180f;
                return new ShelfPlace(
                    new Vector3(deep * MathF.Sin(angle), row.Height, -deep * MathF.Cos(angle)), row.Lean, -degrees);
            }

            float wide = form.KeepsWidth ? 1f : rowWidth / UsualWidth;
            float x = (row.Aside + row.Width * ((slot + 0.5f) / row.Count - 0.5f)) * wide;
            return new ShelfPlace(new Vector3(x, row.Height, deep), row.Lean, 0f);
        }

        private readonly struct Row
        {
            public readonly int Count;
            public readonly float Height;
            public readonly float Depth;
            public readonly float Width;
            public readonly float Lean;
            public readonly float Aside;

            public Row(int count, float height, float depth, float width, float lean = 0f, float aside = 0f)
            {
                Count = count;
                Height = height;
                Depth = depth;
                Width = width;
                Lean = lean;
                Aside = aside;
            }
        }

        private sealed class Form
        {
            public readonly ShelfTop Top;
            public readonly bool KeepsWidth;
            public readonly bool IsRound;
            public readonly Row[] Rows;

            public Form(ShelfTop top, bool keepsWidth, bool isRound, params Row[] rows)
            {
                Top = top;
                KeepsWidth = keepsWidth;
                IsRound = isRound;
                Rows = rows;
            }
        }
    }
}
