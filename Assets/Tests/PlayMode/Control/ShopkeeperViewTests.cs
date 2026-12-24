using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.View;
using TapHoa.Logic.Feature;
using TapHoa.Tests.PlayMode.App;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.PlayMode.Control
{
    /// <summary>AC-1 and AC-2 of shopkeeper-control story 007: the model follows the rules and moves only itself.</summary>
    public class ShopkeeperViewTests
    {
        private const float Tolerance = 0.0005f;

        private readonly List<Object> _created = new List<Object>();

        private FakeShopkeeper _shopkeeper;
        private FakeCarryStack _carry;
        private FakeTime _time;
        private ShopkeeperView _view;
        private Transform _body;

        [SetUp]
        public void SetUp()
        {
            _shopkeeper = new FakeShopkeeper();
            _carry = new FakeCarryStack();
            _time = new FakeTime();
            _view = RequiredViews.CreateShopkeeper(_created);
            _body = _view.transform.GetChild(0);
            _view.Bind(_shopkeeper, _carry, new FixedTuning(), _time, new FakeShelfSwap(), null, null, null);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created) Object.DestroyImmediate(created);
            _created.Clear();
        }

        [Test]
        public void LateTick_AnyPlace_FollowsTheRules()
        {
            _shopkeeper.Position = new NVector2(-1.2f, -2.6f);
            _shopkeeper.FacingDegrees = 90f;

            Tick(0.03f);

            Assert.AreEqual(new Vector3(-1.2f, 0f, -2.6f), _view.transform.position);
            Assert.Less(Vector3.Distance(Vector3.right, _view.transform.forward), Tolerance);
            Assert.AreEqual(new NVector2(-1.2f, -2.6f), _shopkeeper.Position);
        }

        [Test]
        public void LateTick_Walking_IsUpInTheMiddleOfAStepAndDownAtItsEnd()
        {
            _shopkeeper.IsMoving = true;
            _shopkeeper.StepPhase = 0.5f;
            Tick(0.1f);
            Assert.AreEqual(0.05f, _body.localPosition.y, Tolerance);

            _shopkeeper.StepPhase = 1f;
            Tick(0.03f);
            Assert.AreEqual(0f, _body.localPosition.y, Tolerance);

            _shopkeeper.StepPhase = 1.5f;
            Tick(0.03f);
            Assert.AreEqual(0.05f, _body.localPosition.y, Tolerance);
        }

        // Carry-stock story 005.
        [Test]
        public void LateTick_BoxesInTheHands_LeansBackFurtherWithEach()
        {
            float[] lean = new float[3];
            for (int boxes = 0; boxes < 3; boxes++)
            {
                for (int i = 0; i < 40; i++) Tick(0.03f);
                lean[boxes] = Quaternion.Angle(Quaternion.identity, _body.localRotation);
                Assert.LessOrEqual(_body.up.z, 0.0001f);
                _carry.Held.Add(new BoxData("good_noodle", 6, 3, false));
            }

            Assert.AreEqual(0f, lean[0], 0.01f);
            Assert.Greater(lean[1], 1f);
            Assert.Greater(lean[2], lean[1] + 1f);
        }

        [Test]
        public void LateTick_StopInTheAir_ComesDownSmoothly()
        {
            _shopkeeper.IsMoving = true;
            _shopkeeper.StepPhase = 0.5f;
            Tick(0.1f);
            _shopkeeper.Stop();

            Tick(0.04f);
            Assert.AreEqual(0.025f, _body.localPosition.y, Tolerance);
            Tick(0.04f);
            Assert.AreEqual(0f, _body.localPosition.y, Tolerance);
        }

        [Test]
        public void LateTick_AfterStopping_IsEightPercentLowerThenAsBefore()
        {
            // At a whole number of breaths, so only the squash counts.
            _time.RealTime = 2.4;
            _shopkeeper.IsMoving = true;
            Tick(0f);
            _shopkeeper.Stop();

            _time.RealDelta = 0f;
            _time.RealTime += 0.075;
            _view.LateTick();
            Assert.AreEqual(0.92f + BreathAt(0.075f), _body.localScale.y, 0.001f);
            Assert.Greater(_body.localScale.x, 1f);

            _time.RealTime = 2.4 + 0.151;
            _view.LateTick();
            Assert.AreEqual(1f + BreathAt(0.151f), _body.localScale.y, 0.001f);

            _time.RealTime = 4.8;
            _view.LateTick();
            Assert.AreEqual(1f, _body.localScale.y, Tolerance);
        }

        [Test]
        public void LateTick_Standing_BreathesThreePercent()
        {
            _time.RealTime = 1.2;
            _view.LateTick();
            Assert.AreEqual(1.03f, _body.localScale.y, Tolerance);
            Assert.Less(_body.localScale.x, 1f);

            _time.RealTime = 2.4;
            _view.LateTick();
            Assert.AreEqual(Vector3.one, _body.localScale);
        }

        [Test]
        public void Unbind_AfterBinding_LeavesNoListener()
        {
            Assert.AreEqual(1, _shopkeeper.ListenerCount);

            _view.Unbind();
            _view.Unbind();

            Assert.AreEqual(0, _shopkeeper.ListenerCount);
        }

        private static float BreathAt(float seconds) =>
            0.03f * (0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * seconds / 2.4f));

        private void Tick(float seconds)
        {
            _time.Advance(seconds);
            _view.LateTick();
        }
    }
}
