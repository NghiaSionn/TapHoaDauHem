using System.Collections.Generic;
using TapHoa.Game.Data;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Shows the problems of a shop map under its fields, and draws its cells and points in the Scene window while
    /// the asset is selected. Rules: ADR-0003, section 4. Main thread only.
    /// </summary>
    [CustomEditor(typeof(ShopMapAsset))]
    public sealed class ShopMapAssetEditor : UnityEditor.Editor
    {
        private const float PointRadius = 0.12f;

        private readonly List<DataProblem> _problems = new List<DataProblem>();

        // Null when the map breaks a rule.
        private ShopMap _map;

        /// <inheritdoc/>
        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck())
            {
                Rebuild();
            }

            foreach (DataProblem problem in _problems)
            {
                EditorGUILayout.HelpBox(problem.Message, MessageType.Error);
            }
        }

        private void OnEnable()
        {
            Rebuild();
            Undo.undoRedoPerformed += Rebuild;
            SceneView.duringSceneGui += DrawMap;
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Rebuild;
            SceneView.duringSceneGui -= DrawMap;
        }

        private void Rebuild()
        {
            _problems.Clear();
            MapRules.TryBuild(((ShopMapAsset)target).ToSource(), out _map, _problems);
            SceneView.RepaintAll();
        }

        private void DrawMap(SceneView view)
        {
            if (_map == null || Event.current.type != EventType.Repaint) return;

            for (int i = 0; i < _map.Width * _map.Depth; i++)
            {
                DrawCell(new Cell(i % _map.Width, i / _map.Width));
            }

            ShopAnchors anchors = _map.Anchors;
            DrawPoint(anchors.AlleyPoint, "Alley", Color.magenta);
            DrawPoint(anchors.Door, "Door", Color.cyan);
            DrawPoint(anchors.CounterSpot, "Shopkeeper", Color.yellow);
            for (int i = 0; i < anchors.QueueSpots.Count; i++)
            {
                DrawPoint(anchors.QueueSpots[i], "Queue " + i, Color.white);
            }
        }

        private void DrawCell(Cell cell)
        {
            CellKind kind = _map.KindAt(cell);
            if (kind == CellKind.Outside) return;

            Vector3 middle = FloorSpace.ToUnity(_map.CellCenter(cell));
            const float Half = ShopMap.CellSize / 2f;
            var corners = new[]
            {
                middle + new Vector3(-Half, 0f, -Half), middle + new Vector3(-Half, 0f, Half),
                middle + new Vector3(Half, 0f, Half), middle + new Vector3(Half, 0f, -Half),
            };
            Handles.DrawSolidRectangleWithOutline(corners, ColorOf(kind), new Color(0f, 0f, 0f, 0.4f));
        }

        private static Color ColorOf(CellKind kind)
        {
            switch (kind)
            {
                case CellKind.Floor: return new Color(0.4f, 0.8f, 0.4f, 0.35f);
                case CellKind.Alley: return new Color(0.4f, 0.6f, 0.95f, 0.35f);
                case CellKind.Aisle: return new Color(0.95f, 0.85f, 0.35f, 0.35f);
                default: return new Color(0.9f, 0.3f, 0.3f, 0.45f);
            }
        }

        private static void DrawPoint(NVector2 point, string label, Color color)
        {
            Vector3 position = FloorSpace.ToUnity(point);
            Handles.color = color;
            Handles.DrawSolidDisc(position, Vector3.up, PointRadius);
            Handles.Label(position, label);
        }
    }
}
