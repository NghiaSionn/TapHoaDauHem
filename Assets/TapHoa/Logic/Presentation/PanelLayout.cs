using System;
using System.Numerics;
using TapHoa.Logic.Core;

namespace TapHoa.Logic.Presentation
{
    /// <summary>Where everything of the panel goes, in dp from its upper left corner, with y going down.</summary>
    /// <example><code>ScreenRect place = grid.CellAt(2);</code></example>
    public readonly struct PanelGrid
    {
        private readonly float _tileWidth;
        private readonly float _tileHeight;
        private readonly float _left;

        internal PanelGrid(
            float width, int columns, float top, float viewHeight, float contentHeight, float tileWidth,
            float tileHeight)
        {
            Width = width;
            Columns = columns;
            Top = top;
            ViewHeight = viewHeight;
            ContentHeight = contentHeight;
            _tileWidth = tileWidth;
            _tileHeight = tileHeight;
            _left = (width - columns * (tileWidth + PanelLayout.Gap) + PanelLayout.Gap) / 2f;
        }

        /// <summary>Width of the panel.</summary>
        public float Width { get; }

        /// <summary>Cells beside each other, at least 1.</summary>
        public int Columns { get; }

        /// <summary>Where the list starts, under the bar and the counter.</summary>
        public float Top { get; }

        /// <summary>Height of the part of the list that is seen.</summary>
        public float ViewHeight { get; }

        /// <summary>Height of the whole list with its margins. More than <see cref="ViewHeight"/> scrolls.</summary>
        public float ContentHeight { get; }

        /// <summary>Returns the place of a cell inside the list.</summary>
        public ScreenRect CellAt(int index)
        {
            var min = new Vector2(
                _left + index % Columns * (_tileWidth + PanelLayout.Gap),
                PanelLayout.VerticalMargin + index / Columns * (_tileHeight + PanelLayout.Gap));
            return new ScreenRect(min, min + new Vector2(_tileWidth, _tileHeight));
        }
    }

    /// <summary>
    /// Works out the panel for a screen. Rules: design/gdd/computer-panel.md, panel_layout. Pure function, thread-safe.
    /// </summary>
    public static class PanelLayout
    {
        /// <summary>Height of the bar with the tabs, in dp.</summary>
        public const float BarHeight = 56f;

        /// <summary>Height of the line about the boxes at the door, in dp.</summary>
        public const float CounterHeight = 32f;

        /// <summary>Space between two cells, in dp.</summary>
        public const float Gap = 8f;

        /// <summary>Space over and under the cells, in dp.</summary>
        public const float VerticalMargin = 12f;

        /// <summary>The least space beside the cells, in dp.</summary>
        public const float SideMargin = 16f;

        /// <summary>A narrower panel has no room for the names of the tabs, in dp.</summary>
        public const float WidthWithTabNames = 360f;

        /// <summary>Returns the places for this many cells.</summary>
        /// <param name="safeSize">Width and height of the safe area, in dp.</param>
        /// <param name="cells">Cells in the list.</param>
        /// <param name="hasCounter">True for the goods.</param>
        /// <param name="tuning">The sizes.</param>
        /// <example><code>PanelGrid grid = PanelLayout.Compute(safeSize, panel.GoodCount, true, tuning.Value);</code></example>
        public static PanelGrid Compute(Vector2 safeSize, int cells, bool hasCounter, PanelTuning tuning)
        {
            float width = safeSize.X * tuning.WidthShare;
            int columns = Math.Max((int)((width - 2f * SideMargin + Gap) / (tuning.TileWidth + Gap)), 1);
            int rows = (cells + columns - 1) / columns;
            float top = BarHeight + (hasCounter ? CounterHeight : 0f);
            float content = rows == 0 ? 0f : rows * (tuning.TileHeight + Gap) - Gap + 2f * VerticalMargin;
            return new PanelGrid(
                width, columns, top, safeSize.Y - top, content, tuning.TileWidth, tuning.TileHeight);
        }
    }
}
