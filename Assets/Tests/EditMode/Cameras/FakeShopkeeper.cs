using System;
using System.Numerics;
using TapHoa.Logic.Core;

namespace TapHoa.Tests.EditMode.Cameras
{
    /// <summary>An <see cref="IShopkeeper"/> that stands where the test puts it.</summary>
    /// <example><code>shopkeeper.Position += new Vector2(3.6f * dt, 0f);</code></example>
    internal sealed class FakeShopkeeper : IShopkeeper
    {
        public event Action Footstep { add { } remove { } }

        public event Action Stopped { add { } remove { } }

        public Vector2 Position { get; set; }

        public float FacingDegrees => 0f;

        public bool IsMoving { get; set; }

        public float SpeedFactor => 0f;

        public float StepPhase => 0f;
    }
}
