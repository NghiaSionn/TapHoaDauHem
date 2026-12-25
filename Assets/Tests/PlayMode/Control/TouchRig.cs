using System;
using System.Collections.Generic;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Tests.PlayMode.App;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using NVector2 = System.Numerics.Vector2;
using Object = UnityEngine.Object;

namespace TapHoa.Tests.PlayMode.Control
{
    /// <summary>
    /// The touch surface and the joystick without a GameRoot, set up like the scene of the game, with one button on a
    /// higher canvas.
    /// </summary>
    internal sealed class TouchRig : IDisposable
    {
        private const float ButtonSize = 60f;

        private readonly List<Object> _created = new List<Object>();

        public TouchRig(bool isLoaded = true, bool hasInsets = false)
        {
            var events = new GameObject("EventSystem");
            _created.Add(events);
            events.SetActive(false);
            events.AddComponent<EventSystem>().sendNavigationEvents = false;
            events.AddComponent<InputSystemUIInputModule>().pointerBehavior = UIPointerBehavior.AllPointersAsIs;
            events.SetActive(true);

            ScreenMetrics metrics;
            View = hasInsets
                ? RequiredViews.CreateTouch<InsetMetrics>(_created, out metrics)
                : RequiredViews.CreateTouch(_created, out metrics);
            Metrics = metrics;
            Surface = View.GetComponentInChildren<TouchSurface>();
            Base = View.transform.Find("Base").GetComponent<Image>();
            Knob = View.transform.Find("Knob").GetComponent<Image>();
            Stick = new FloatingStick(Finger, Metrics, Tuning);
            View.Bind(Finger, Stick, Decor, Saves, Metrics, Tuning, Time, new IOverlayScreen[] { Photos });
            if (isLoaded) Saves.FinishLoading();
            View.LateTick();
            CreateButton();
        }

        public TouchView View { get; }

        public ScreenMetrics Metrics { get; }

        public TouchSurface Surface { get; }

        public Image Base { get; }

        public Image Knob { get; }

        public FloatingStick Stick { get; }

        public FingerCapture Finger { get; } = new FingerCapture();

        public DecorSession Decor { get; } = new DecorSession();

        public FakeSaves Saves { get; } = new FakeSaves();

        public FixedTuning Tuning { get; } = new FixedTuning();

        public FakeTime Time { get; } = new FakeTime();

        public FakePhotoScreen Photos { get; } = new FakePhotoScreen();

        public Canvas ButtonCanvas { get; private set; }

        public int Clicks { get; private set; }

        /// <summary>A free place, in the middle of the left half.</summary>
        public Vector2 Free => new Vector2(Screen.width * 0.3f, Screen.height * 0.5f);

        /// <summary>The middle of the button.</summary>
        public Vector2 OnButton => new Vector2(Screen.width * 0.8f, Screen.height * 0.5f);

        public static Vector2 ToUnity(NVector2 point) => new Vector2(point.X, point.Y);

        public void Dispose()
        {
            View.Unbind();
            foreach (Object created in _created) Object.DestroyImmediate(created);
        }

        /// <summary>A phone with a camera hole on the left and a bar at the bottom, a tenth of the screen each.</summary>
        public sealed class InsetMetrics : ScreenMetrics
        {
            protected override Rect SystemSafeArea => Rect.MinMaxRect(
                Screen.width * 0.1f, Screen.height * 0.1f, Screen.width, Screen.height);
        }

        private void CreateButton()
        {
            var canvas = new GameObject("Buttons", typeof(Canvas), typeof(GraphicRaycaster));
            _created.Add(canvas);
            ButtonCanvas = canvas.GetComponent<Canvas>();
            ButtonCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ButtonCanvas.sortingOrder = 10;
            var button = new GameObject("Button", typeof(Image), typeof(Button));
            button.transform.SetParent(canvas.transform, false);
            ((RectTransform)button.transform).sizeDelta = new Vector2(ButtonSize, ButtonSize);
            button.transform.position = OnButton;
            button.GetComponent<Button>().onClick.AddListener(() => Clicks++);
        }
    }
}
