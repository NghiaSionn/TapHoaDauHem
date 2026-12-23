using System;
using System.Collections.Generic;
using System.Numerics;
using TapHoa.Logic.Core;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Layout;

namespace TapHoa.Tests.EditMode.Control
{
    /// <summary>A real shopkeeper on a real grid. The test holds the joystick and the camera.</summary>
    /// <example><code>
    /// var rig = new ControlRig(ControlRig.WideRoom());
    /// rig.Steer(Vector2.UnitY, 1f);
    /// rig.Run(1f);
    /// </code></example>
    internal sealed class ControlRig
    {
        /// <summary>One frame at 30 fps.</summary>
        public const float Frame = 1f / 30f;

        public ControlRig(ShopMapSource source = null, bool isPlaced = true)
        {
            LayoutRig = new LayoutRig(source ?? WideRoom());
            Shopkeeper = new Shopkeeper(Layout, Stick, Camera, Decor, Tuning, Log);
            Shopkeeper.Footstep += () => Footsteps++;
            Shopkeeper.Stopped += () =>
            {
                Stops++;
                WasMovingInStopped |= Shopkeeper.IsMoving;
            };
            if (isPlaced) Shopkeeper.PlaceAt(Layout.Anchors.CounterSpot, Layout.Anchors.CounterFacingDegrees);
        }

        public LayoutRig LayoutRig { get; }

        public IShopLayoutRead Layout => LayoutRig.Layout;

        public Shopkeeper Shopkeeper { get; }

        public FakeStick Stick { get; } = new FakeStick();

        public FakeCamera Camera { get; } = new FakeCamera();

        public DecorSession Decor { get; } = new DecorSession();

        public FakeTuned<ShopkeeperTuning> Tuning { get; } = new FakeTuned<ShopkeeperTuning>(Numbers());

        public FakeLog Log { get; } = new FakeLog();

        public int Footsteps { get; private set; }

        public int Stops { get; private set; }

        public bool WasMovingInStopped { get; private set; }

        /// <summary>The numbers of the MVP. The test names the ones it changes.</summary>
        public static ShopkeeperTuning Numbers(
            float maxSpeed = 3.6f, float stickRadius = 56f, float edgeGuard = 16f, float deadZone = 0.1f,
            float fullTilt = 0.5f, float accelTime = 0.08f, float stopTime = 0.06f, float turnRate = 720f,
            float stepHzMin = 2.2f, float stepHzMax = 3.4f, float bodyRadius = 0.3f, float squashAmount = 0.08f,
            float squashTime = 0.15f) =>
            new ShopkeeperTuning(
                maxSpeed, stickRadius, edgeGuard, deadZone, fullTilt, accelTime, stopTime, turnRate, stepHzMin,
                stepHzMax, bodyRadius, squashAmount, squashTime);

        /// <summary>A free floor of 30 by 30 m. The start is in the middle, facing away from the camera.</summary>
        public static ShopMapSource WideRoom()
        {
            var rows = new string[40];
            Array.Fill(rows, new string('L', 40));
            ShopMapSource room = MapSamples.Room(rows);
            room.CounterSpot = new Vector2(20.5f, 20.5f) * ShopMap.CellSize;
            return room;
        }

        public void Steer(Vector2 direction, float tilt)
        {
            Stick.IsHeld = true;
            Stick.Direction = Vector2.Normalize(direction);
            Stick.Tilt = tilt;
        }

        public void Release() => Stick.IsHeld = false;

        /// <summary>Runs whole frames and returns the position after each one.</summary>
        public List<Vector2> Run(float seconds, float frame = Frame)
        {
            var positions = new List<Vector2>();
            int frames = (int)MathF.Round(seconds / frame);
            for (int i = 0; i < frames; i++)
            {
                Shopkeeper.Tick(frame);
                positions.Add(Shopkeeper.Position);
            }

            return positions;
        }

        /// <summary>Runs one frame and returns the speed in it, in metres per second.</summary>
        public float RunFrameAndMeasure(float frame = Frame)
        {
            Vector2 before = Shopkeeper.Position;
            Shopkeeper.Tick(frame);
            return Vector2.Distance(before, Shopkeeper.Position) / frame;
        }

        internal sealed class FakeStick : IStickInput
        {
            private Vector2 _direction;
            private float _tilt;

            public bool IsHeld { get; set; }

            public Vector2 Direction
            {
                get => IsHeld ? _direction : Vector2.Zero;
                set => _direction = value;
            }

            public float Tilt
            {
                get => IsHeld ? _tilt : 0f;
                set => _tilt = value;
            }
        }

        internal sealed class FakeCamera : ICameraView
        {
            public float YawDegrees { get; set; }

            public bool TryScreenToFloor(Vector2 screen, out Vector2 floor) => throw new NotSupportedException();

            public Vector2 FloorToScreen(Vector2 floor, float height) => throw new NotSupportedException();
        }
    }
}
