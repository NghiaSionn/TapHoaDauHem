using System.Collections.Generic;
using System.Text;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// A small panel in the top left corner of development builds with one line for each check of
    /// <see cref="SelfCheck"/>. Built from code because it is a tool for testing phones, not game UI. It writes its
    /// text once, uses no clock, takes no touches and has no subscriptions. Main thread only.
    /// </summary>
    /// <example><code>SelfCheckView.Create(transform, Debug.isDebugBuild, new SelfCheck(json), screen);</code></example>
    public sealed class SelfCheckView : GameView
    {
        // Sizes are in dp.
        private const float FontSize = 12f;
        private const float Margin = 8f;
        private const float Padding = 6f;

        private static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.75f);

        /// <summary>
        /// Runs <paramref name="check"/> and shows the results on a new child of <paramref name="parent"/>, which
        /// must be active. Does neither when <paramref name="isDevelopmentBuild"/> is false.
        /// </summary>
        /// <example><code>SelfCheckView.Create(transform, Debug.isDebugBuild, new SelfCheck(json), screen);</code></example>
        public static void Create(
            Transform parent, bool isDevelopmentBuild, SelfCheck check, IScreenMetrics metrics)
        {
            if (!isDevelopmentBuild)
            {
                return;
            }

            var screen = new GameObject("SelfCheck", typeof(Canvas), typeof(SelfCheckView));
            screen.transform.SetParent(parent, false);
            screen.GetComponent<SelfCheckView>().Build(check.Run(), metrics);
        }

        /// <summary>Does nothing: this view has no subscriptions.</summary>
        public override void Unbind()
        {
        }

        private void Build(IReadOnlyList<SelfCheckResult> results, IScreenMetrics metrics)
        {
            float pixelsPerDp = metrics.PixelsPerDp;
            var root = GetComponent<Canvas>();
            root.renderMode = RenderMode.ScreenSpaceOverlay;
            root.scaleFactor = pixelsPerDp;

            // The root canvas holds no graphics of its own (ADR-0006).
            RectTransform panel = CreateChild("Panel", transform);
            panel.gameObject.AddComponent<Canvas>().overrideSorting = true;
            var background = panel.gameObject.AddComponent<Image>();
            background.color = PanelColor;
            background.raycastTarget = false;

            var text = CreateChild("Text", panel).gameObject.AddComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSize = FontSize;
            text.text = Describe(results);

            var size = new Vector2(text.preferredWidth, text.preferredHeight);
            text.rectTransform.sizeDelta = size;
            text.rectTransform.anchoredPosition = new Vector2(Padding, -Padding);
            panel.sizeDelta = size + 2f * Padding * Vector2.one;

            // The wider side inset, so the panel is still clear of the camera hole after the phone turns around.
            ScreenRect safeArea = metrics.SafeAreaPixels;
            float side = Mathf.Max(safeArea.Min.X, metrics.SizePixels.X - safeArea.Max.X) / pixelsPerDp;
            float top = (metrics.SizePixels.Y - safeArea.Max.Y) / pixelsPerDp;
            panel.anchoredPosition = new Vector2(side + Margin, -(top + Margin));
        }

        private static string Describe(IReadOnlyList<SelfCheckResult> results)
        {
            var lines = new StringBuilder();
            for (int i = 0; i < results.Count; i++)
            {
                if (i > 0)
                {
                    lines.Append('\n');
                }

                lines.Append(results[i].Name).Append(results[i].Passed ? ": OK" : ": FAIL");
            }

            return lines.ToString();
        }

        // Placed from the top left corner of its parent.
        private static RectTransform CreateChild(string name, Transform parent)
        {
            var child = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            child.SetParent(parent, false);
            child.anchorMin = child.anchorMax = child.pivot = new Vector2(0f, 1f);
            return child;
        }
    }
}
