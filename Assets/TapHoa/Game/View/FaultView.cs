using System;
using TapHoa.Game.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// The message that stays on the screen after the game has stopped for good. It sits in the scene from the
    /// start and needs no Bind, so it also works when the game could not be put together. It builds its parts only
    /// when it is shown. Rules: ADR-0004, section 7; ADR-0006, section 8. Main thread only.
    /// </summary>
    /// <example><code>_faultView.Show(ReloadScene);</code></example>
    public sealed class FaultView : MonoBehaviour
    {
        private const int SortingOrder = 90;

        // Sizes are in dp, for a phone held sideways as 360 dp high, like the self-check screen.
        private const float ScreenHeight = 360f;
        private const float Height = 56f;
        private const float SidePadding = 28f;
        private const float FontSize = 18f;
        private const float EdgeWidth = 2f;

        // Texture pixels for each dp, enough for the sharpest phones.
        private const int Sharpness = 4;
        private const float DefaultPixelsPerUnit = 100f;

        private static readonly Color PillColor = new Color32(0xFF, 0xF4, 0xE0, 0xFF);
        private static readonly Color TextColor = new Color32(0x2E, 0x2A, 0x36, 0xFF);

        // Here and not from Bind, which a broken game never calls: ADR-0012, section 8.
        [SerializeField, Tooltip("Every text of the game.")]
        private UiTextAsset _texts;

        private Texture2D _circle;
        private Sprite _pill;

        /// <summary>Shows the message. A second call does nothing.</summary>
        /// <param name="onTapped">Called each time the player taps the message.</param>
        /// <example><code>_faultView.Show(ReloadScene);</code></example>
        public void Show(Action onTapped)
        {
            if (_pill != null)
            {
                return;
            }

            _circle = CreateCircle((int)Height * Sharpness);
            _pill = CreatePill(_circle);

            var canvasObject = new GameObject("Fault", typeof(Canvas), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortingOrder;
            canvas.scaleFactor = Screen.height / ScreenHeight;

            var background = CreateCentered("Pill", canvas.transform).gameObject.AddComponent<Image>();
            background.sprite = _pill;
            background.type = Image.Type.Sliced;
            var button = background.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => onTapped());

            var text = CreateCentered("Text", background.transform).gameObject.AddComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = FontSize;
            text.color = TextColor;
            text.text = _texts == null ? "" : _texts.Get(UiTextId.Fault);

            float width = text.preferredWidth;
            text.rectTransform.sizeDelta = new Vector2(width, Height);
            background.rectTransform.sizeDelta = new Vector2(width + 2f * SidePadding, Height);
        }

        private void OnDestroy()
        {
            Destroy(_pill);
            Destroy(_circle);
        }

        private static RectTransform CreateCentered(string name, Transform parent)
        {
            var child = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static Texture2D CreateCircle(int size)
        {
            float radius = size / 2f;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                var fromCenter = new Vector2(i % size + 0.5f - radius, i / size + 0.5f - radius);
                float inside = radius - fromCenter.magnitude;
                Color color = Color.Lerp(TextColor, PillColor, inside - EdgeWidth * Sharpness);
                color.a = Mathf.Clamp01(inside);
                pixels[i] = color;
            }

            var circle = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            circle.SetPixels32(pixels);
            circle.Apply(false, true);
            return circle;
        }

        // The middle stretches, the two half circles keep their shape.
        private static Sprite CreatePill(Texture2D circle)
        {
            float half = circle.width / 2f - 1f;
            return Sprite.Create(
                circle, new Rect(0f, 0f, circle.width, circle.height), new Vector2(0.5f, 0.5f),
                Sharpness * DefaultPixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(half, half, half, half));
        }
    }
}
