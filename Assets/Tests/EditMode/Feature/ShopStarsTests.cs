using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace TapHoa.Tests.EditMode.Feature
{
    // design/gdd/shop-stars.md
    public class ShopStarsTests
    {
        private const int Dirty = 4;
        private const int Pretty = 16;
        private const float Fine = 12f;
        private const float Long = 40f;
        private const float Gap = 12f;

        private readonly List<Opinion> _opinions = new List<Opinion>();
        private CustomerRig _rig;
        private FakeTuned<StarTuning> _tuning;
        private ShopStars _stars;
        private int _litter;
        private int _decor;

        [SetUp]
        public void SetUp()
        {
            _opinions.Clear();
            _litter = 0;
            _decor = Pretty;
            _rig = new CustomerRig(isAtCounter: true);
            _tuning = new FakeTuned<StarTuning>(Numbers());
            _stars = Create();
            _stars.OpinionShown += _opinions.Add;
        }

        // AC-STAR-01: with a weight of 1 the mark of the shop is the mark of the last guest.
        [TestCase(0, 1f)]
        [TestCase(1, 0.75f)]
        [TestCase(Dirty, 0f)]
        [TestCase(Dirty + 2, 0f)]
        public void Visit_Litter_SetsTheCleanMark(int litter, float expected)
        {
            _litter = litter;

            Serve();

            Assert.AreEqual(expected, _stars.MarkOf(ShopMark.Clean), 1e-5f);
        }

        // AC-STAR-01
        [TestCase(0, 0f)]
        [TestCase(Pretty / 2, 0.5f)]
        [TestCase(Pretty * 3, 1f)]
        public void Visit_Decor_SetsThePrettyMark(int points, float expected)
        {
            _decor = points;

            Serve();

            Assert.AreEqual(expected, _stars.MarkOf(ShopMark.Pretty), 1e-5f);
        }

        // AC-STAR-01
        [Test]
        public void Visit_OneEmptyShelf_HalvesTheStockedMark()
        {
            _rig.SetStock(CustomerRig.Noodle, 0);
            _rig.Spawn(1, CustomerRig.Noodle, 0);

            UntilVisits(1);

            Assert.AreEqual(0.5f, _stars.MarkOf(ShopMark.Stocked), 1e-5f);
        }

        // AC-STAR-01: nobody waited, so the quick mark stays as it was.
        [Test]
        public void Visit_EmptyHands_IsNotStockedAndLeavesTheQuickMark()
        {
            for (int i = 0; i < 4; i++) _rig.SetStock(i, 0);
            _rig.Spawn(1, CustomerRig.Noodle, 0);

            UntilVisits(1);

            Assert.AreEqual((0f, 0.5f), (_stars.MarkOf(ShopMark.Stocked), _stars.MarkOf(ShopMark.Quick)));
        }

        // AC-STAR-01
        [Test]
        public void Visit_LongWait_LowersTheQuickMark()
        {
            _rig.Shopkeeper.Position = CustomerRig.Away;
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => guest.Hand.Count == 1);
            _rig.Run(Long + 5f);
            Assert.AreEqual(0.5f, _stars.MarkOf(ShopMark.Quick), "Nobody has paid yet.");
            _rig.Shopkeeper.Position = CustomerRig.CounterSpot;

            UntilVisits(1);

            Assert.AreEqual(0f, _stars.MarkOf(ShopMark.Quick));
        }

        // AC-STAR-02
        [Test]
        public void Visit_UntilTheGuestIsGone_CountsOnce()
        {
            int visits = 0;
            _rig.Customers.VisitEnded += _ => visits++;
            _rig.Spawn(1, CustomerRig.Noodle);

            _rig.Until(() => _rig.All.Count == 0);

            Assert.AreEqual(1, visits);
        }

        // AC-STAR-03
        [Test]
        public void Stars_NewShop_AreThree() => Assert.AreEqual(3f, _stars.Stars, 1e-5f);

        // AC-STAR-03
        [TestCase(true, 5f, 1.2f)]
        [TestCase(false, 1f, 0.85f)]
        public void Stars_ManyGuestsOfOneMind_ReachTheEnd(bool isFine, float stars, float factor)
        {
            _tuning.Value = Numbers(weight: 0.6f);
            if (!isFine)
            {
                _litter = Dirty;
                _decor = 0;
                _rig.Shopkeeper.Position = CustomerRig.Away;
            }

            for (int i = 0; i < 14; i++)
            {
                if (isFine) Serve();
                else ServeLate();
            }

            // Unhappy guests who bought still found their goods, so that mark is full.
            float expected = isFine ? stars : stars + 1f;
            Assert.AreEqual(expected, _stars.Stars, 0.01f);
            if (isFine) Assert.AreEqual(factor, _stars.GuestFactor, 0.001f);
        }

        // AC-STAR-04
        [TestCase(Dirty, Pretty, ShopMark.Clean)]
        [TestCase(1, 0, ShopMark.Pretty)]
        [TestCase(0, Pretty, ShopMark.AllGood)]
        public void Visit_LowestMark_IsWhatTheGuestShows(int litter, int decor, ShopMark expected)
        {
            _litter = litter;
            _decor = decor;

            Serve();

            Assert.AreEqual(expected, _opinions.Single().Mark);
        }

        // AC-STAR-04: three of four is no reason to say anything.
        [Test]
        public void Visit_NothingReallyWrong_ShowsNothing()
        {
            _litter = 1;

            Serve();

            Assert.IsEmpty(_opinions);
        }

        // AC-STAR-04
        [Test]
        public void Visit_SoonAfterAnother_ShowsNothingYet()
        {
            _litter = Dirty;
            _tuning.Value = Numbers(gap: 500f);
            Serve();
            Serve();
            Assert.AreEqual(1, _opinions.Count);

            _rig.Run(500);
            Serve();

            Assert.AreEqual(2, _opinions.Count);
        }

        // AC-STAR-05
        [TestCase(0.5f, 20)]
        [TestCase(1f, 10)]
        [TestCase(2f, 5)]
        public void GuestFactor_ChangesTheTimeBetweenGuests(float factor, int seconds)
        {
            var random = new ScriptedRandom();
            var rig = new CustomerRig(
                random: random, tuning: CustomerRig.Numbers(gapMin: 10f, gapMax: 10f, firstSpawn: 0f, maxCustomers: 50));
            rig.Customers.ComeFor(new FixedStars(factor));
            int entered = 0;
            rig.Customers.CustomerEntered += _ => entered++;

            // The first one came before the stars were there, and so did the time of the second one.
            rig.Until(() => entered == 2);
            double first = rig.Now;

            rig.Until(() => entered == 3);
            double second = rig.Now;

            Assert.AreEqual(seconds, second - first, 0.11);
        }

        // AC-STAR-06
        [Test]
        public void Restore_WhatWasSaved_HasTheSameStars()
        {
            _litter = 1;
            _decor = 5;
            Serve();
            ShopStars other = Create();

            Assert.IsTrue(other.TryRestore(_stars.Capture(), new LoadReport()));

            Assert.AreEqual(_stars.Stars, other.Stars, 0.005f);
            for (int i = 0; i < 4; i++) Assert.AreEqual(_stars.MarkOf((ShopMark)i), other.MarkOf((ShopMark)i), 0.001f);
        }

        // AC-STAR-06
        [TestCase("{\"v\":2,\"clean\":900}")]
        [TestCase("{\"clean\":900}")]
        [TestCase("nonsense")]
        public void Restore_UnknownText_IsRejected(string json) =>
            Assert.IsFalse(_stars.TryRestore(json, new LoadReport()));

        // AC-STAR-06
        [Test]
        public void Restore_ImpossibleNumbers_StayInRange()
        {
            Assert.IsTrue(_stars.TryRestore(
                "{\"v\":1,\"clean\":9000,\"pretty\":-5,\"stocked\":1000,\"quick\":0}", new LoadReport()));

            Assert.AreEqual(3f, _stars.Stars, 1e-5f);
        }

        // AC-STAR-07
        [Test]
        public void Read_EveryFrame_AllocatesNothing()
        {
            float sum = 0f;
            TestDelegate read = () => sum += _stars.Stars + _stars.GuestFactor + _stars.MarkOf(ShopMark.Quick);
            read();

            Assert.That(read, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void Check_DefaultNumbers_HaveNoProblem()
        {
            var problems = new List<DataProblem>();

            StarTuning.Check(Numbers(weight: 0.08f), "stars", problems);

            Assert.IsEmpty(problems);
        }

        [Test]
        public void Check_ShortestWaitOverTheLongest_IsAnError()
        {
            var problems = new List<DataProblem>();

            StarTuning.Check(new StarTuning(4, 16, 12f, 12f, 0.08f, 0.5f, 12f, 0.85f, 1.2f), "stars", problems);

            Assert.AreEqual(1, problems.Count(problem => problem.Message.Contains("wait long")));
        }

        private static StarTuning Numbers(float weight = 1f, float gap = Gap) =>
            new StarTuning(Dirty, Pretty, Fine, Long, weight, 0.5f, gap, 0.85f, 1.2f);

        private ShopStars Create() =>
            new ShopStars(_rig.Customers, () => _litter, () => _decor, _rig.Clock, _tuning, _rig.Layout.Json);

        private void Serve()
        {
            _rig.Restock();
            _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => _rig.All.Count == 0);
        }

        private void ServeLate()
        {
            _rig.Shopkeeper.Position = CustomerRig.Away;
            _rig.Restock();
            CustomerInfo guest = _rig.Spawn(1, CustomerRig.Noodle);
            _rig.Until(() => guest.Hand.Count == 1);
            _rig.Run(Long + 5f);
            _rig.Shopkeeper.Position = CustomerRig.CounterSpot;
            _rig.Until(() => _rig.All.Count == 0);
        }

        private void UntilVisits(int count)
        {
            int visits = 0;
            Action<VisitInfo> add = _ => visits++;
            _rig.Customers.VisitEnded += add;
            _rig.Until(() => visits == count);
            _rig.Customers.VisitEnded -= add;
        }

        private sealed class FixedStars : IShopStars
        {
            public FixedStars(float factor) => GuestFactor = factor;

            public event Action<Opinion> OpinionShown
            {
                add { }
                remove { }
            }

            public float Stars => 3f;

            public float GuestFactor { get; }

            public float MarkOf(ShopMark mark) => 0.5f;
        }
    }
}
