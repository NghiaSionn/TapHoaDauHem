using System;
using NUnit.Framework;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>The roof and the wall to the street: design/gdd/shop-layout.md, core rule 2.</summary>
    public class HouseFadeTests
    {
        private const float DoorZ = -3f;
        private const float Inside = -2f;
        private const float Doorstep = -3.9f;
        private const float Street = -4.6f;
        private const float Frame = 0.1f;

        [Test]
        public void Start_ShopkeeperInside_ShowsTheHouseThenOpensIt()
        {
            HouseFade fade = Create(firstLook: 0.5f);

            Run(fade, Inside, 4);
            Assert.AreEqual(1f, fade.Shown);

            Run(fade, Inside, 7);
            Assert.AreEqual(0f, fade.Shown);
        }

        [Test]
        public void Tick_OutAndInAgain_ClosesAndOpens()
        {
            HouseFade fade = Opened();

            Run(fade, Street, 2);
            Assert.AreEqual(0.5f, fade.Shown, 0.001f);
            Run(fade, Street, 3);
            Assert.AreEqual(1f, fade.Shown);

            Run(fade, Inside, 5);
            Assert.AreEqual(0f, fade.Shown);
        }

        [Test]
        public void Tick_OnTheDoorstep_StaysAsItWas()
        {
            HouseFade fade = Opened();

            Run(fade, Doorstep, 5);
            Assert.AreEqual(0f, fade.Shown);

            Run(fade, Street, 5);
            Run(fade, Doorstep, 5);
            Assert.AreEqual(1f, fade.Shown);
        }

        [Test]
        public void Tick_Decorating_OpensAtOnceEvenFromTheStreet()
        {
            HouseFade fade = Create(firstLook: 5f);

            for (int i = 0; i < 5; i++) fade.Tick(Street, true, Frame);

            Assert.AreEqual(0f, fade.Shown);
        }

        [TestCase(-1f, 1f)]
        [TestCase(float.NaN, 1f)]
        [TestCase(1f, 0f)]
        [TestCase(1f, float.NaN)]
        public void Constructor_ImpossibleTime_Throws(float firstLook, float fadeTime) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new HouseFade(DoorZ, firstLook, fadeTime));

        private static HouseFade Create(float firstLook) => new HouseFade(DoorZ, firstLook, 4 * Frame);

        private static HouseFade Opened()
        {
            HouseFade fade = Create(firstLook: 0f);
            Run(fade, Inside, 5);
            return fade;
        }

        private static void Run(HouseFade fade, float shopkeeperZ, int frames)
        {
            for (int i = 0; i < frames; i++) fade.Tick(shopkeeperZ, false, Frame);
        }
    }
}
