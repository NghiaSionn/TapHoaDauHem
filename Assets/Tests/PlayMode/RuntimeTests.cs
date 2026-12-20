using System.Collections;
using NUnit.Framework;
using TapHoa.Logic.Presentation;
using UnityEngine;
using UnityEngine.TestTools;

namespace TapHoa.Tests.PlayMode
{
    /// <summary>Example play mode test: rules in TapHoa.Logic run inside a live game loop.</summary>
    public class RuntimeTests
    {
        [UnityTest]
        public IEnumerator Logic_InPlayMode_RunsAcrossFrames()
        {
            var buffer = new char[7];
            int firstFrame = Time.frameCount;

            yield return null;
            int length = MoneyFormat.Write(60, buffer, 0);

            Assert.IsTrue(Application.isPlaying);
            Assert.Greater(Time.frameCount, firstFrame);
            Assert.AreEqual("60k", new string(buffer, 0, length));
        }
    }
}
