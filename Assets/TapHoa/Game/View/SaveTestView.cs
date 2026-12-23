using System;
using TapHoa.Logic.Foundation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapHoa.Game.View
{
    /// <summary>
    /// Buttons and numbers for trying out saving on a phone, in the lower left corner. Only a development build
    /// creates it. Remove it together with <see cref="SaveTestSection"/>. Main thread only.
    /// </summary>
    /// <example><code>SaveTestView.Create(transform, section, wallet, clock, saveService, commands);</code></example>
    public sealed class SaveTestView : MonoBehaviour
    {
        // Sizes are in dp, for a phone held sideways as 360 dp high, like the self-check screen.
        private const float ScreenHeight = 360f;
        private const float ButtonWidth = 64f;
        private const float ButtonHeight = 48f;
        private const float Gap = 8f;
        private const float TextWidth = 180f;
        private const float TextHeight = 64f;
        private const float FontSize = 12f;
        private const int FramesBetweenRefreshes = 30;

        private static readonly Color BackColor = new Color(0f, 0f, 0f, 0.75f);

        private SaveTestSection _section;
        private IWallet _wallet;
        private GameClock _clock;
        private ISaveService _saveService;
        private ICommandRunner _commands;
        private TMP_Text _text;
        private float _nextX;
        private int _framesToRefresh;

        /// <summary>Creates the panel as a child of <paramref name="parent"/>, which must be active.</summary>
        /// <example><code>SaveTestView.Create(transform, section, Wallet, Clock, saveService, this);</code></example>
        public static void Create(
            Transform parent,
            SaveTestSection section,
            IWallet wallet,
            GameClock clock,
            ISaveService saveService,
            ICommandRunner commands)
        {
            var panel = new GameObject("SaveTest", typeof(Canvas), typeof(GraphicRaycaster), typeof(SaveTestView));
            panel.transform.SetParent(parent, false);
            var view = panel.GetComponent<SaveTestView>();
            view._section = section;
            view._wallet = wallet;
            view._clock = clock;
            view._saveService = saveService;
            view._commands = commands;
            view.Build();
        }

        private void Build()
        {
            float pixelsPerDp = Screen.height / ScreenHeight;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.scaleFactor = pixelsPerDp;

            Rect safeArea = Screen.safeArea;
            _nextX = Mathf.Max(safeArea.xMin, Screen.width - safeArea.xMax) / pixelsPerDp + Gap;
            float bottom = safeArea.yMin / pixelsPerDp + Gap;

            _text = CreateLabel("Numbers", TextWidth, TextHeight, bottom + ButtonHeight + Gap);
            AddButton("Buy -1", bottom, _section.Buy);
            AddButton("+50", bottom, _section.AddMoney);
            AddButton("20 KB", bottom, _section.MakeHeavy);
            AddButton("Fault", bottom, () => throw new InvalidOperationException("The Fault button was tapped"));
        }

        // Not every frame: new text makes garbage. Its own Update, so the numbers can also be read after a fault.
        private void Update()
        {
            if (_framesToRefresh-- <= 0)
            {
                _framesToRefresh = FramesBetweenRefreshes;
                Refresh();
            }
        }

        private void AddButton(string label, float bottom, Action command)
        {
            TMP_Text text = CreateLabel(label, ButtonWidth, ButtonHeight, bottom);
            text.alignment = TextAlignmentOptions.Center;
            text.text = label;
            var button = text.transform.parent.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() =>
            {
                _commands.Run(command);
                Refresh();
            });
            _nextX += ButtonWidth + Gap;
        }

        // A dark box with text in it, placed from the lower left corner.
        private TMP_Text CreateLabel(string name, float width, float height, float bottom)
        {
            RectTransform box = CreateChild(name, transform, width, height);
            box.anchoredPosition = new Vector2(_nextX, bottom);
            box.gameObject.AddComponent<Image>().color = BackColor;

            var text = CreateChild("Text", box, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            text.raycastTarget = false;
            text.fontSize = FontSize;
            text.margin = new Vector4(Gap, Gap / 2f, Gap, Gap / 2f);
            return text;
        }

        private static RectTransform CreateChild(string name, Transform parent, float width, float height)
        {
            var child = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            child.SetParent(parent, false);
            child.anchorMin = child.anchorMax = child.pivot = Vector2.zero;
            child.sizeDelta = new Vector2(width, height);
            return child;
        }

        private void Refresh() => _text.text =
            $"Money {_wallet.Balance}, bought {_section.Purchases}: {(_section.IsMatching ? "OK" : "WRONG")}\n" +
            $"Day {_clock.DayCount}, {(int)_clock.TimeOfDay} s, played {(int)_clock.GameTime} s\n" +
            $"{_saveService.Outcome}";
    }
}
