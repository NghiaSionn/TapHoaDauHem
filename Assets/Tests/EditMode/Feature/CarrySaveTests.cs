using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>Carry-stock story 004: saving and loading the boxes in the hands.</summary>
    public class CarrySaveTests
    {
        // AC-CAR-16
        [Test]
        public void Reload_TwoBoxes_AreTheSame()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Candy, 7, cost: 1, opened: true), BoxRig.Box(BoxRig.Noodle, 6));

            Assert.AreEqual("candy 7@1*, noodle 6@3", rig.Reload().HandsText);
        }

        // AC-CAR-17
        [TestCase(6, 20, 6)]
        [TestCase(5, 0, 6)]
        public void TryRestore_ThirdBox_GoesToTheDoorOrIsPaidBack(int atTheDoor, int refund, int afterwards)
        {
            var rig = new BoxRig(isLoaded: false);
            rig.Place(Enumerable.Range(0, atTheDoor).Select(i => (i, BoxRig.Box(BoxRig.Snack, 6))).ToArray());

            Assert.AreEqual(refund, BoxRig.Restore(rig.Carry, BoxRig.CarryJson(
                BoxRig.Box(BoxRig.Noodle, 6), BoxRig.Box(BoxRig.Soda, 5), BoxRig.Box(BoxRig.Candy, 5, 4, true))));

            Assert.AreEqual("noodle 6@3, soda 5@3", rig.HandsText);
            Assert.AreEqual(afterwards, rig.Ordering.DoorBoxes.Count);
            if (refund == 0) StringAssert.EndsWith("5:candy 5@4*", rig.DoorText);
            Assert.IsEmpty(rig.Take());
        }

        // AC-CAR-29
        [Test]
        public void TryRestore_TooManyAndNoUnits_AreRepaired()
        {
            var rig = new BoxRig(isLoaded: false);

            int refund = BoxRig.Restore(
                rig.Carry, BoxRig.CarryJson(BoxRig.Box(BoxRig.Noodle, 9), BoxRig.Box(BoxRig.Candy, 0)));

            Assert.AreEqual(0, refund);
            Assert.AreEqual("noodle 6@3", rig.HandsText);
            Assert.AreEqual(2, rig.Log.Warnings.Count);
        }

        [TestCase("good_nothing")]
        [TestCase(BoxRig.Unsold)]
        public void TryRestore_GoodsThatNobodyCanSell_ArePaidBack(string goodId)
        {
            var rig = new BoxRig(isLoaded: false);

            Assert.AreEqual(20, BoxRig.Restore(
                rig.Carry, BoxRig.CarryJson(BoxRig.Box(goodId, 5, cost: 4), BoxRig.Box(BoxRig.Noodle, 6))));

            Assert.AreEqual("noodle 6@3", rig.HandsText);
        }

        // AC-CAR-31
        [Test]
        public void Reload_StandingNextToABox_DoesNotPickItUp()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 3, opened: true));
            rig.GoTo(BoxRig.BoxSpots[0]);
            Assert.AreEqual("0:noodle 3@3*", rig.DoorText);

            BoxRig loaded = rig.Reload();
            loaded.Run(1f);
            Assert.AreEqual("", loaded.HandsText);

            loaded.GoTo(BoxRig.Away);
            loaded.GoTo(BoxRig.BoxSpots[0]);
            Assert.AreEqual("noodle 3@3*", loaded.HandsText);
        }

        // Picked up in the ring and still there: loading is not a new visit.
        [Test]
        public void Reload_OpenedBoxInTheRing_StaysInTheHands()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 3, opened: true));
            rig.Shopkeeper.Position = BoxRig.Door;

            BoxRig loaded = rig.Reload();
            loaded.Run(1f);

            Assert.AreEqual("noodle 3@3*", loaded.HandsText);
        }

        // A unit in the air belongs to the shelf already.
        [Test]
        public void Reload_WhileAUnitFlies_NeitherLosesNorDoublesIt()
        {
            var rig = new BoxRig();
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));
            rig.GoToShelf(BoxRig.Noodle);
            rig.Run(0.2f);

            BoxRig loaded = rig.Reload();

            Assert.AreEqual("noodle 4@3*", loaded.HandsText);
            Assert.AreEqual(2, loaded.Shelf().OnShelf);
        }

        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"v\":2,\"boxes\":[]}")]
        public void TryRestore_DamagedSection_EmptiesTheHands(string json)
        {
            var rig = new BoxRig(isLoaded: false);
            rig.Hold(BoxRig.Box(BoxRig.Noodle, 6));

            Assert.IsFalse(rig.Carry.TryRestore(json, new LoadReport()));
            Assert.AreEqual("noodle 6@3", rig.HandsText);

            rig.Carry.SetDamaged();
            Assert.AreEqual("", rig.HandsText);
        }
    }
}
