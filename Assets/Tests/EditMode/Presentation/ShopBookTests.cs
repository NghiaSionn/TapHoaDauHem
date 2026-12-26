using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Core;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Logic.Presentation;
using TapHoa.Tests.EditMode.Fakes;
using TapHoa.Tests.EditMode.Feature;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>The book of the shop, its door, and the habits. design/gdd/helpers.md.</summary>
    public class ShopBookTests : IHelpers, IOldPackaging
    {
        private const float KnockTime = 2f;

        private readonly FakeRealTime _time = new FakeRealTime();
        private readonly FakeComfort _comfort = new FakeComfort();
        private readonly List<string> _calls = new List<string>();
        private DecorSession _decor;
        private ShopBook _book;
        private KnockAnswer _answer;

        public event Action<HelperDef> Met;

        public event Action ShiftChanged { add { } remove { } }

        public event Action<string> BoxOpened;

        public event Action Changed { add { } remove { } }

        IReadOnlyList<HelperDef> IHelpers.All => HelpersTests.Numbers().People;

        IReadOnlyList<string> IOldPackaging.All => Array.Empty<string>();

        public int KnownCount => 1;

        private HelperRole _role;

        public int NextPrice { get; private set; }

        public float StarChance => 0.2f;

        public int KnocksToStar => 4;

        event Action<HelperDef> IHelpers.GotBetter { add { } remove { } }

        int IHelpers.SkillOf(string id) => 0;

        float IHelpers.PaceOf(HelperRole role) => 1f;

        void IHelpers.AddWork(HelperRole role)
        {
        }

        [SetUp]
        public void SetUp()
        {
            Met = null;
            BoxOpened = null;
            _comfort.IsCalm = false;
            _answer = KnockAnswer.Ok;
            NextPrice = 300;
            _role = HelperRole.Resting;
            _calls.Clear();
            _decor = new DecorSession();
            _book = new ShopBook(this, this, _decor, _time, new FakeTuned<HelperTuning>(HelpersTests.Numbers()), _comfort);
            _book.PageChanged += page => _calls.Add(page.ToString());
        }

        [TestCase(false, KnockTime)]
        [TestCase(true, 0.3f)]
        public void Knock_FromTheBook_ShowsTheDoorAndThenThePerson(bool isCalm, float seconds)
        {
            _comfort.IsCalm = isCalm;
            _book.Knock();
            Assert.IsEmpty(_calls);

            _book.Open();
            _book.Knock();
            Assert.AreEqual("help_a", _book.Person.Id);
            _time.RealTime += seconds - 0.01f;
            _book.Tick();
            Assert.AreEqual(BookPage.Knocking, _book.Page);
            _time.RealTime += 0.02f;
            _book.Tick();
            _book.GoOn();

            CollectionAssert.AreEqual(new[] { "Open", "knock", "Knocking", "Met", "Open" }, _calls);
        }

        [Test]
        public void GoOn_WhileKnocking_SkipsToThePerson()
        {
            _book.Open();
            _book.Knock();
            _book.GoOn();

            Assert.AreEqual((BookPage.Met, 0f), (_book.Page, _book.Progress));
        }

        [Test]
        public void Knock_NotEnoughMoney_StaysInTheBookAndSaysSo()
        {
            var rejected = new List<KnockAnswer>();
            _book.Rejected += rejected.Add;
            _answer = KnockAnswer.NotEnoughMoney;
            _book.Open();

            _book.Knock();

            CollectionAssert.AreEqual(new[] { KnockAnswer.NotEnoughMoney }, rejected);
            Assert.AreEqual((BookPage.Open, _time.RealTime), (_book.Page, _book.RejectedAt));
        }

        [Test]
        public void TapPerson_AtTheCounterAndNot_SendsThemToRestOrToWork()
        {
            _book.TapPerson("help_a");
            Assert.AreEqual(HelperRole.Resting, _role);

            _book.Open();
            _book.TapPerson("help_a");
            Assert.AreEqual(HelperRole.Counter, _role);
            _book.TapPerson("help_a");
            Assert.AreEqual(HelperRole.Resting, _role);
        }

        [Test]
        public void HasNews_SomebodyCameOrAFreeKnock_IsGoneOnceTheBookWasOpen()
        {
            Assert.IsFalse(_book.HasNews);
            Met?.Invoke(null);
            Assert.IsTrue(_book.HasNews);
            _book.Open();
            _book.Close();
            Assert.IsFalse(_book.HasNews);
            BoxOpened?.Invoke("good_noodle");
            Assert.IsTrue(_book.HasNews);
            _book.Open();
            Assert.IsFalse(_book.HasNews);

            // It stays until somebody came.
            NextPrice = 0;
            Assert.IsTrue(_book.HasNews);
            _answer = KnockAnswer.NotYet;
            Assert.IsFalse(_book.HasNews);
        }

        [Test]
        public void Decorate_BookIsOpen_ClosesIt()
        {
            _book.Open();

            _decor.Enter();

            Assert.IsFalse(_book.IsOpen);
        }

        [Test]
        public void LevelNews_LevelsHelperBoxAndTicket_EachShowTheirNotice()
        {
            var saves = new FakeSaveService { IsLoaded = true };
            var tuning = new FakeTuned<LevelTuning>(ShopLevelTests.Numbers());
            var level = new ShopLevel(saves, tuning, new Game.App.JsonUtilityJson());
            var notices = new NoticeQueue(HudRig.Tuning());
            var shown = new List<string>();
            new LevelNews(level, this, this, ShopLevelTests.Catalog(), tuning, notices);

            void Do(Action act)
            {
                act();
                for (int i = 0; i < 40; i++)
                {
                    _time.RealTime += 1;
                    notices.Tick(true, _time.RealTime);
                    if (notices.TryGetCurrent(out NoticeId id, out _) && shown.LastOrDefault() != id.ToString()) shown.Add(id.ToString());
                }
            }

            Do(() => ShopLevelTests.Reach(level, 2));
            Do(() => ShopLevelTests.Reach(level, ShopLevelTests.KnockLevel));
            Do(() => Met?.Invoke(HelpersTests.Numbers().People[1]));
            Do(() => BoxOpened?.Invoke("good_noodle"));
            Do(() => { ShopLevelTests.Reach(level, ShopLevelTests.LastLevel); for (int i = 0; i < 30; i++) level.AddUnit(default); });

            CollectionAssert.AreEqual(new[] { "NewGoods", "LitterBegins", "SomebodyKnocks", "OldBox", "ShelvesWork", "OrdersWork", "CleanerWorks", "TicketEarned" }, shown);
        }

        // A habit stands still at both ends, never jumps, and no two look the same.
        [Test]
        public void HelperMotion_EveryHabit_MovesWithoutAJump()
        {
            var seen = new HashSet<string>();
            foreach (HelperHabit habit in Enum.GetValues(typeof(HelperHabit)))
            {
                HelperPose before = HelperMotion.Idle(habit, 0);
                float most = 0f;
                for (int i = 1; i <= 360; i++)
                {
                    HelperPose pose = HelperMotion.Idle(habit, i / 30d);
                    foreach (float step in new[]
                    {
                        pose.LeftArm - before.LeftArm, pose.RightArm - before.RightArm, pose.Turn - before.Turn,
                        pose.Lean - before.Lean, pose.Nod - before.Nod, 100f * (pose.Height - before.Height),
                    })
                    {
                        most = Math.Max(most, Math.Abs(step));
                    }

                    before = pose;
                }

                Assert.That(most, Is.InRange(0.5f, 12f), habit.ToString());
                HelperPose middle = HelperMotion.Idle(habit, 1.9);
                Assert.IsTrue(seen.Add($"{middle.LeftArm:0} {middle.RightArm:0} {middle.Turn:0} {middle.Lean:0} {middle.Nod:0}"));
            }
        }

        public bool Knows(string id) => true;

        public HelperDef At(HelperRole role) => null;

        public HelperRole RoleOf(string id) => _role;

        public void SetRole(string id, HelperRole role) => _role = role;

        public void SendOn(string id) =>
            _role = _role == HelperRole.Resting ? HelperRole.Counter : HelperRole.Resting;

        public KnockAnswer CanKnock() => _answer;

        public KnockAnswer TryKnock(out HelperDef person)
        {
            person = _answer == KnockAnswer.Ok ? new HelperDef("help_a", "A", "Hi", false) : null;
            if (person != null) _calls.Add("knock");
            return _answer;
        }

        public bool Has(string goodId) => false;

        public bool IsOn(string goodId) => false;

        public void Toggle(string goodId) => _calls.Add("toggle " + goodId);
    }
}
