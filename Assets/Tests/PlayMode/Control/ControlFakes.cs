using System;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.PlayMode.Control
{
    /// <summary>A save service that the test finishes loading.</summary>
    internal sealed class FakeSaves : ISaveService
    {
        public bool IsLoaded { get; private set; }

        public LoadOutcome Outcome => LoadOutcome.NewGame;

        public DateTime LastSaveUtc => default;

        public event Action Loaded;

        public int ListenerCount => Loaded?.GetInvocationList().Length ?? 0;

        public void Register(ISaveSection section) { }

        public void RequestSave(SaveReason reason) { }

        public void FinishLoading()
        {
            IsLoaded = true;
            Loaded?.Invoke();
        }
    }

    /// <summary>A clock that the test turns.</summary>
    internal sealed class FakeTime : IRealTime
    {
        public float RealDelta { get; set; }

        public double RealTime { get; set; }

        public void Advance(float seconds)
        {
            RealDelta = seconds;
            RealTime += seconds;
        }
    }

    /// <summary>Numbers that stay the same.</summary>
    internal sealed class FixedTuning : ITuned<ShopkeeperTuning>
    {
        public ShopkeeperTuning Value { get; } = new ShopkeeperTuning(
            3.6f, 56f, 16f, 0.1f, 0.5f, 0.08f, 0.06f, 720f, 2.2f, 3.4f, 0.3f, 0.08f, 0.15f);
    }

    /// <summary>A shopkeeper that the test puts anywhere.</summary>
    internal sealed class FakeShopkeeper : IShopkeeper
    {
        public Vector2 Position { get; set; }

        public float FacingDegrees { get; set; }

        public bool IsMoving { get; set; }

        public float SpeedFactor { get; set; }

        public float StepPhase { get; set; }

        public event Action Footstep;

        public event Action Stopped;

        public int ListenerCount =>
            (Stopped?.GetInvocationList().Length ?? 0) + (Footstep?.GetInvocationList().Length ?? 0);

        public void Stop()
        {
            IsMoving = false;
            Stopped?.Invoke();
        }
    }

    /// <summary>The screen with the photos, opened by the test.</summary>
    internal sealed class FakePhotoScreen : IOverlayScreen
    {
        public event Action OpenChanged;

        public bool IsOpen { get; private set; }

        public void Set(bool isOpen)
        {
            IsOpen = isOpen;
            OpenChanged?.Invoke();
        }
    }
}
