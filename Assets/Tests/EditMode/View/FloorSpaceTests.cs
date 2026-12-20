using NUnit.Framework;
using TapHoa.Game.View;
using UnityEngine;
using NVector2 = System.Numerics.Vector2;

namespace TapHoa.Tests.EditMode.View
{
    /// <summary>AC-2 of app-shell story 002. Values are copied, never computed, so equality is exact.</summary>
    public class FloorSpaceTests
    {
        [TestCase(3f, 7f)]
        [TestCase(-3f, -7f)]
        [TestCase(0f, 0f)]
        [TestCase(0.1f, 0.7f)]
        public void ToUnity_WithoutHeight_MapsXToXAndYToZ(float x, float y)
        {
            Vector3 position = FloorSpace.ToUnity(new NVector2(x, y));

            Assert.AreEqual(x, position.x);
            Assert.AreEqual(0f, position.y);
            Assert.AreEqual(y, position.z);
        }

        [Test]
        public void ToUnity_WithHeight_SetsY()
        {
            Vector3 position = FloorSpace.ToUnity(new NVector2(3f, 7f), 2f);

            Assert.AreEqual(3f, position.x);
            Assert.AreEqual(2f, position.y);
            Assert.AreEqual(7f, position.z);
        }

        [TestCase(3f, 7f)]
        [TestCase(-3f, -7f)]
        [TestCase(0f, 0f)]
        [TestCase(0.1f, 0.7f)]
        public void ToFloor_AfterToUnity_ReturnsSamePoint(float x, float y)
        {
            var floor = new NVector2(x, y);

            NVector2 result = FloorSpace.ToFloor(FloorSpace.ToUnity(floor));

            Assert.AreEqual(floor, result);
        }

        [Test]
        public void ToFloor_PositionAboveFloor_IgnoresHeight()
        {
            NVector2 result = FloorSpace.ToFloor(new Vector3(3f, 2f, 7f));

            Assert.AreEqual(new NVector2(3f, 7f), result);
        }
    }
}
