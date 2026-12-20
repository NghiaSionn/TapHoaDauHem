using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TapHoa.Game.Data;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEditor;
using UnityEngine;

namespace TapHoa.Tests.EditMode.Data
{
    /// <summary>AC-1 of app-shell story 008: numbers are copied from the asset to an immutable object.</summary>
    public class TuningAssetTests
    {
        private const int Price = 25;
        private const int OtherPrice = 40;
        private const float Delay = 0.75f;

        private SampleTuningAsset _asset;

        [SetUp]
        public void SetUp()
        {
            _asset = ScriptableObject.CreateInstance<SampleTuningAsset>();
            SetNumbers(Price, Delay);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_asset);
        }

        [Test]
        public void Read_KnownNumbers_CopiesEveryField()
        {
            SampleTuning read = _asset.Read();

            Assert.AreEqual(Price, read.Price);
            Assert.AreEqual(Delay, read.Delay);
        }

        [Test]
        public void Value_KnownNumbers_HasEveryField()
        {
            ITuned<SampleTuning> tuned = new TunedValue<SampleTuning>(_asset);

            Assert.AreEqual(Price, tuned.Value.Price);
            Assert.AreEqual(Delay, tuned.Value.Delay);
        }

        [Test]
        public void Read_ReturnedType_CannotBeChanged()
        {
            System.Type type = _asset.Read().GetType();
            PropertyInfo[] properties = type.GetProperties();

            Assert.IsNotEmpty(properties);
            Assert.IsEmpty(properties.Where(p => p.SetMethod != null).Select(p => p.Name));
            Assert.IsEmpty(type.GetFields().Where(f => !f.IsInitOnly && !f.IsLiteral).Select(f => f.Name));
        }

        [Test]
        public void Read_AssetChangedLater_KeepsItsNumbers()
        {
            SampleTuning read = _asset.Read();

            SetNumbers(OtherPrice, Delay * 2);

            Assert.AreEqual(Price, read.Price);
            Assert.AreEqual(Delay, read.Delay);
            Assert.AreEqual(OtherPrice, _asset.Read().Price, "The asset did not change");
        }

        private void SetNumbers(int price, float delay)
        {
            var serialized = new SerializedObject(_asset);
            serialized.FindProperty("_price").intValue = price;
            serialized.FindProperty("_delay").floatValue = delay;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
