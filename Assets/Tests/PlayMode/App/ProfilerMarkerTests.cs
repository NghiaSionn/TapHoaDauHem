using System.Collections;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TapHoa.Tests.PlayMode.App
{
    /// <summary>The systems with a time budget of their own show up by name in the Profiler.</summary>
    public class ProfilerMarkerTests : GameRootTestBase
    {
        private const string ShopScene = "Shop";
        private const int Frames = 5;

        // More than the test needs: a full recorder starts over.
        private const int Capacity = 64;

        private int _originalFrameRate;

        // GameRoot sets the frame rate of the whole app.
        [SetUp]
        public void SetUp() => _originalFrameRate = Application.targetFrameRate;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (SceneManager.GetSceneByName(ShopScene).isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(ShopScene);
            }

            Application.targetFrameRate = _originalFrameRate;
        }

        [UnityTest]
        public IEnumerator Marker_WhileShopRuns_IsHitOncePerFrame(
            [Values("TapHoa.Clock", "TapHoa.Shopkeeper", "TapHoa.CameraRig")] string marker)
        {
            yield return SceneManager.LoadSceneAsync(ShopScene, LoadSceneMode.Additive);
            yield return null;

            using ProfilerRecorder recorder = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, marker, Capacity);
            for (int i = 0; i <= Frames; i++)
            {
                yield return null;
            }

            Assert.IsTrue(recorder.Valid, "No marker with this name");
            Assert.AreEqual(Frames + 1, recorder.Count, "Frames recorded");

            // Recording started in the middle of the first frame, after Update.
            for (int i = 1; i < recorder.Count; i++)
            {
                Assert.AreEqual(1, recorder.GetSample(i).Count, "Hits in frame " + i);
            }
        }
    }
}
