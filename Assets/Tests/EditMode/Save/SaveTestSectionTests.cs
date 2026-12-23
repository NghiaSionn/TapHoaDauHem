using System.Linq;
using System.Text;
using NUnit.Framework;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Save
{
    /// <summary>Save-load story 006: the part of the save file that only exists to try saving out.</summary>
    public class SaveTestSectionTests
    {
        private SaveRig _rig;
        private SaveTestSection _section;

        [SetUp]
        public void SetUp() => (_rig, _section) = Start(new FakeSaveStorage());

        [Test]
        public void Buy_And_AddMoney_SurviveASaveAndMatch()
        {
            _section.Buy();
            _section.AddMoney();
            _section.Buy();
            _section.Buy();
            _rig.Service.SaveNowBlocking();

            (SaveRig rig, SaveTestSection section) = Start(_rig.Storage);

            Assert.AreEqual(107, rig.Wallet.Balance);
            Assert.AreEqual(3, section.Purchases);
            Assert.IsTrue(section.IsMatching);
        }

        [Test]
        public void Buy_WithoutMoney_ChangesNothing()
        {
            _rig.Wallet.TrySpend(59, MoneyReason.Restock);
            _section.Buy();
            _section.Buy();

            Assert.AreEqual(0, _rig.Wallet.Balance);
            Assert.AreEqual(1, _section.Purchases);
            Assert.IsTrue(_section.IsMatching);
        }

        [Test]
        public void IsMatching_BalanceFromAnotherSave_IsFalse()
        {
            Assert.IsTrue(_section.IsMatching);

            _rig.Wallet.TrySpend(5, MoneyReason.Restock);

            Assert.IsFalse(_section.IsMatching);
        }

        [Test]
        public void SetDamaged_IsNeverMatching()
        {
            _section.SetDamaged();

            Assert.IsFalse(_section.IsMatching);
        }

        [Test]
        public void MakeHeavy_FileIsNearlyTwentyKilobytes_AndLoads()
        {
            _section.MakeHeavy();
            _section.Buy();
            _rig.Service.SaveNowBlocking();

            Assert.That(Encoding.UTF8.GetByteCount(_rig.Storage.Writes.Single()), Is.InRange(15 * 1024, 20 * 1024));
            (_, SaveTestSection section) = Start(_rig.Storage);
            Assert.AreEqual(1, section.Purchases);
            Assert.IsTrue(section.IsMatching);
        }

        private static (SaveRig Rig, SaveTestSection Section) Start(FakeSaveStorage storage)
        {
            var rig = new SaveRig(storage, new ISaveUpgrade[0]);
            var section = new SaveTestSection(rig.Wallet, rig.Json);
            rig.Service.Register(section);
            rig.Start();
            return (rig, section);
        }
    }
}
