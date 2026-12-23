using System.IO;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.View;
using TapHoa.Logic.Core;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Cameras;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using NVector3 = System.Numerics.Vector3;

namespace TapHoa.Tests.EditMode.Rings
{
    /// <summary>Story 004: the ring on the floor, with real rules behind it.</summary>
    public class RingViewTests
    {
        private const float Frame = 1f / 60f;
        private const float Tolerance = 0.0005f;

        private RingRig _rig;
        private RealTimeCounter _time;
        private RingView _view;
        private Transform _ring;
        private Transform _disc;

        [SetUp]
        public void SetUp()
        {
            _rig = new RingRig();
            _time = new RealTimeCounter();

            var spot = new GameObject("Counter", typeof(SpotMarker));
            _ring = new GameObject("Ring").transform;
            _ring.SetParent(spot.transform, false);
            _disc = new GameObject("Disc").transform;
            _disc.SetParent(_ring, false);
            Write(spot.GetComponent<SpotMarker>(), "_id", p => p.stringValue = RingRig.Counter);

            _view = spot.AddComponent<RingView>();
            Write(_view, "_ring", p => p.objectReferenceValue = _ring);
            Write(_view, "_disc", p => p.objectReferenceValue = _disc);
            _view.Bind(_rig.Rings, _time);
            Run();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        // AC-1

        [Test]
        public void Ring_NobodyInside_IsAsWideAsTheSpotAndStill()
        {
            for (int i = 0; i < 90; i++)
            {
                Run();
                Assert.AreEqual(1.2f, _ring.localScale.x, Tolerance);
            }

            Assert.AreEqual(1.2f, _ring.localScale.y, Tolerance);
            _rig.Tuning.Value = RingRig.Numbers(counter: 0.7f);
            Run();
            Assert.AreEqual(1.4f, _ring.localScale.x, Tolerance);
        }

        [Test]
        public void Ring_ShopkeeperComesIn_GrowsInTheSameFrame()
        {
            _rig.Place(RingRig.Counter, 0f);
            Run();

            // A tenth of a second to get there, so one frame is a sixth of the way.
            Assert.AreEqual(1.2f * (1f + 0.06f / 6f), _ring.localScale.x, Tolerance);
        }

        [Test]
        public void Ring_ShopkeeperInside_BreathesOnceASecond()
        {
            _rig.Place(RingRig.Counter, 0f);
            Run(60);
            float[] sizes = Enumerable.Range(0, 60).Select(_ => { Run(); return _ring.localScale.x / 1.2f; }).ToArray();

            Assert.AreEqual(1.09f, sizes.Max(), Tolerance);
            Assert.AreEqual(1.03f, sizes.Min(), Tolerance);
            Assert.AreEqual(1.06f, sizes.Average(), Tolerance);

            // Widest a quarter of a second after a whole breath, narrowest at three quarters.
            Assert.AreEqual(1.09f, sizes[15], 0.001f);
            Assert.AreEqual(1.03f, sizes[45], 0.001f);
            Run(60);
            Assert.AreEqual(sizes[59], _ring.localScale.x / 1.2f, Tolerance);
        }

        [Test]
        public void Ring_ShopkeeperLeaves_IsStillAfterATenthOfASecond()
        {
            _rig.Place(RingRig.Counter, 0f);
            Run(75);
            _rig.Place(RingRig.Counter, 5f);
            Run();
            Assert.Greater(_ring.localScale.x, 1.21f);

            Run(6);
            Assert.AreEqual(1.2f, _ring.localScale.x, Tolerance);
        }

        [Test]
        public void Ring_ShopkeeperInAnotherSpot_IsStill()
        {
            _rig.Place(RingRig.Delivery, 0f);
            Run(20);

            Assert.AreEqual(1.2f, _ring.localScale.x, Tolerance);
        }

        // AC-2

        [Test]
        public void Disc_Progress_HasTheWidthOfTheRules()
        {
            Assert.IsFalse(_disc.gameObject.activeSelf);

            _rig.Rings.SetProgress(RingRig.Counter, 0.5f);
            Run();
            Assert.IsTrue(_disc.gameObject.activeSelf);
            Assert.AreEqual(0.552f, _disc.lossyScale.x, Tolerance);
            Assert.AreEqual(0.552f, _disc.lossyScale.y, Tolerance);

            // It breathes with the ring, so the gap to the edge stays the same share.
            _rig.Place(RingRig.Counter, 0f);
            Run(75);
            Assert.AreEqual(0.46f * _ring.localScale.x, _disc.lossyScale.x, Tolerance);
            Assert.Greater(_disc.lossyScale.x, 0.552f);

            _rig.Rings.SetProgress(RingRig.Counter, 0f);
            Run();
            Assert.IsFalse(_disc.gameObject.activeSelf);
        }

        [Test]
        public void Ring_WhileTheClockIsStopped_IsNotDrawn()
        {
            _rig.Place(RingRig.Counter, 0f);
            Run(30);

            _rig.Clock.AddPause(PauseReason.Decor);
            Run();
            Assert.IsFalse(_ring.gameObject.activeSelf);

            // It comes back small and grows again.
            _rig.Clock.RemovePause(PauseReason.Decor);
            Run();
            Assert.IsTrue(_ring.gameObject.activeSelf);
            Assert.AreEqual(1.2f * (1f + 0.06f / 6f), _ring.localScale.x, Tolerance);
        }

        // AC-3. design/gdd/interaction-ring.md: 32 dp from the usual camera, on the lowest screen we support.

        [TestCase("counter", SpotKind.Counter)]
        [TestCase("computer", SpotKind.Computer)]
        [TestCase("delivery", SpotKind.Delivery)]
        public void Icon_LowestScreen_DrawingIsWideEnough(string name, SpotKind kind)
        {
            var picture = new Texture2D(2, 2);
            picture.LoadImage(File.ReadAllBytes($"Assets/TapHoa/Art/Rings/icon_ring_{name}.png"));
            Color32[] pixels = picture.GetPixels32();
            int width = picture.width;
            int[] columns = Enumerable.Range(0, pixels.Length).Where(i => pixels[i].a > 127).Select(i => i % width)
                .ToArray();
            Object.DestroyImmediate(picture);
            float share = (columns.Max() - columns.Min() + 1f) / width;

            var pose = CameraMath.Play(
                System.Numerics.Vector2.Zero, CameraSamples.Frame, CameraSamples.Numbers(), 60f);
            float metresPerDp = CameraMath.MetresPerPixel(pose, NVector3.Zero, 360f);

            float dp = share * 2f * RingRig.Numbers().Radius(kind) / metresPerDp;
            Assert.GreaterOrEqual(dp, 32f);
            Assert.Less(share, 0.95f, "The picture is wider than the ring");
        }

        // The measure above holds only when the scene shows that picture as wide as the ring.
        [TestCase("counter")]
        [TestCase("computer")]
        [TestCase("delivery")]
        public void Icon_InTheShop_IsTheRightOneAndAsWideAsTheRing(string name)
        {
            Scene scene = EditorSceneManager.OpenPreviewScene("Assets/TapHoa/Scenes/Shop.unity");
            try
            {
                RingView view = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<RingView>(true))
                    .Single(v => v.Marker.Id == "spot_" + name);
                var ring = view.transform.Find("Ring").GetComponent<SpriteRenderer>();
                var icon = view.transform.Find("Ring/Icon").GetComponent<SpriteRenderer>();

                Assert.AreEqual("ring_" + name, ring.sprite.texture.name);
                Assert.AreEqual("icon_ring_" + name, icon.sprite.texture.name);
                Assert.AreEqual(1f, ring.sprite.rect.width / ring.sprite.pixelsPerUnit, Tolerance);
                float width = icon.sprite.rect.width / icon.sprite.pixelsPerUnit * icon.transform.localScale.x;
                Assert.AreEqual(1f, width, Tolerance);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void HasAllParts_OneMissing_IsFalse([Values("_ring", "_disc")] string field)
        {
            Assert.IsTrue(_view.HasAllParts);

            Write(_view, field, p => p.objectReferenceValue = null);

            Assert.IsFalse(_view.HasAllParts);
        }

        private void Run(int frames = 1)
        {
            for (int i = 0; i < frames; i++)
            {
                _time.Advance(Frame);
                _rig.Rings.Tick(Frame);
                _view.LateTick();
            }
        }

        private static void Write(Object target, string field, System.Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            write(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
