using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Game.View;
using TapHoa.Logic.Foundation;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TapHoa.EditorTools
{
    /// <summary>
    /// Finds what is wrong with the screens of a scene: empty slots, buttons that are too small, pictures that take
    /// touches meant for the shop, and components that are not allowed. Rules: ADR-0012, section 9. Main thread only.
    /// </summary>
    public static class UiSceneCheck
    {
        // design/accessibility-requirements.md: the smallest thing that can be tapped, in dp. One unit is one dp.
        private const float MinTouch = 48f;
        private const float Rounding = 0.01f;

        // The computer panel itself. It stops the touches that would move the shopkeeper behind it.
        private const string PanelBack = "Frame";

        /// <summary>Checks an open scene. The source of a problem is the path of its object.</summary>
        /// <example><code>
        /// problems.AddRange(ShopSceneCheck.Run(ShopSceneCheck.GamePath, UiSceneCheck.Check));
        /// </code></example>
        public static List<DataProblem> Check(Scene scene)
        {
            var problems = new List<DataProblem>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour part in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    // Null is a script that is gone. The object is not known then, only the root.
                    if (part == null) Error(problems, root.transform, "a script is missing");
                    else if (IsOfAScreen(part)) CheckSlots(part, problems);
                }

                foreach (Canvas canvas in root.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas))
                {
                    CheckScreens(canvas, problems);
                }
            }

            return problems;
        }

        // The message about a stopped game makes its canvas later. The shop has a check of its own.
        private static bool IsOfAScreen(MonoBehaviour part) =>
            part is FaultView
            || (part.GetType().Namespace == typeof(FaultView).Namespace && part.GetComponentInParent<Canvas>(true) != null);

        private static void CheckSlots(MonoBehaviour view, List<DataProblem> problems)
        {
            var serialized = new SerializedObject(view);
            SerializedProperty slot = serialized.GetIterator();
            while (slot.NextVisible(true))
            {
                // The slots of Unity itself, such as m_Material, may be empty.
                if (!slot.propertyPath.StartsWith("_", StringComparison.Ordinal)) continue;
                if (slot.propertyType != SerializedPropertyType.ObjectReference || slot.objectReferenceValue != null) continue;

                Error(problems, view.transform, $"{view.GetType().Name}.{slot.propertyPath} is empty");
            }
        }

        private static void CheckScreens(Canvas canvas, List<DataProblem> problems)
        {
            foreach (Component part in canvas.GetComponentsInChildren<Component>(true).Where(part => part != null))
            {
                if (!IsAllowed(part)) Error(problems, part.transform, $"{part.GetType().Name} is not allowed");
                if (part is IPointerClickHandler) CheckTouch(part, problems);
                if (part is Graphic graphic && graphic.raycastTarget && !HasUseForTouches(graphic))
                {
                    Error(problems, part.transform, "takes touches but is no button");
                }
            }
        }

        // These cost time in every frame in which something changes. A tab only holds an icon and a name that stay.
        private static bool IsAllowed(Component part) =>
            part is LayoutGroup ? part.GetComponent<Selectable>() != null
            : !(part is Animator || part is Mask || part is ContentSizeFitter);

        private static bool HasUseForTouches(Graphic graphic) =>
            graphic.name == PanelBack || graphic.GetComponentsInParent<IEventSystemHandler>(true).Length > 0;

        // One picture must be big enough by itself: two halves side by side do not make a button.
        private static void CheckTouch(Component button, List<DataProblem> problems)
        {
            var best = Vector2.zero;
            foreach (Graphic graphic in button.GetComponentsInChildren<Graphic>(true).Where(g => g.raycastTarget))
            {
                Vector4 padding = graphic.raycastPadding;
                Vector2 size = graphic.rectTransform.rect.size
                    - new Vector2(padding.x + padding.z, padding.y + padding.w);
                if (Mathf.Min(size.x, size.y) > Mathf.Min(best.x, best.y)) best = size;
            }

            if (Mathf.Min(best.x, best.y) + Rounding >= MinTouch) return;

            Error(problems, button.transform, $"can be touched on {best.x:0.#} x {best.y:0.#} dp, not {MinTouch} x {MinTouch}");
        }

        private static void Error(List<DataProblem> problems, Transform place, string message) =>
            problems.Add(new DataProblem(Severity.Error, PathOf(place), message));

        private static string PathOf(Transform place) =>
            place.parent == null ? place.name : PathOf(place.parent) + "/" + place.name;
    }
}
