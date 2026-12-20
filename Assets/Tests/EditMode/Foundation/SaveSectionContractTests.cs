using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Foundation
{
    /// <summary>AC-3 of app-shell story 004: how every save section must capture and restore.</summary>
    public class SaveSectionContractTests
    {
        private const int SavedNumber = 42;
        private const int CurrentNumber = 7;

        [Test]
        public void TryRestore_CapturedJson_ReturnsToSavedState()
        {
            FakeSaveSection section = CreateSection(SavedNumber);
            string json = section.Capture();
            section.Number = CurrentNumber;

            bool restored = section.TryRestore(json, new LoadReport());

            Assert.IsTrue(restored);
            Assert.AreEqual(SavedNumber, section.Number);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("null")]
        [TestCase("{\"v\":1")]
        [TestCase("abc")]
        [TestCase("{}")]
        [TestCase("{\"v\":0,\"number\":42}")]
        [TestCase("{\"v\":2,\"number\":42}")]
        [TestCase("{\"v\":1}")]
        [TestCase("{\"v\":1,\"number\":-1}")]
        [TestCase("{\"v\":1,\"number\":101}")]
        public void TryRestore_BadJson_ReturnsFalseAndKeepsState(string json)
        {
            FakeSaveSection section = CreateSection(CurrentNumber);

            bool restored = section.TryRestore(json, new LoadReport());

            Assert.IsFalse(restored);
            Assert.AreEqual(CurrentNumber, section.Number);
        }

        [TestCase("{\"v\":1,\"number\":0}", 0)]
        [TestCase("{\"v\":1,\"number\":100}", 100)]
        public void TryRestore_NumberAtLimit_IsAccepted(string json, int expected)
        {
            FakeSaveSection section = CreateSection(CurrentNumber);

            bool restored = section.TryRestore(json, new LoadReport());

            Assert.IsTrue(restored);
            Assert.AreEqual(expected, section.Number);
        }

        // A known limit, accepted in ADR-0004: JsonUtility reads a field of the wrong type as 0 and reports nothing.
        [Test]
        public void TryRestore_NumberOfWrongType_ReadsAsZero()
        {
            FakeSaveSection section = CreateSection(CurrentNumber);

            bool restored = section.TryRestore("{\"v\":1,\"number\":\"abc\"}", new LoadReport());

            Assert.IsTrue(restored);
            Assert.AreEqual(0, section.Number);
        }

        private static FakeSaveSection CreateSection(int number) =>
            new FakeSaveSection(new JsonUtilityJson()) { Number = number };
    }
}
