using System.Collections.Generic;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>design/gdd/trophies.md, AC-CUP-01, 02 and 04.</summary>
    public class TrophiesTests
    {
        private const string Noodle = "good_noodle";
        private const string Soda = "good_soda";
        private const int StartMoney = 60;

        private static readonly IJson Json = new JsonUtilityJson();

        private Wallet _wallet;
        private FakeSaveService _saves;
        private Trophies _trophies;
        private List<CupWonInfo> _won;

        [SetUp]
        public void SetUp()
        {
            _wallet = new Wallet(new FakeLog(), new FakeTuned<MoneyTuning>(new MoneyTuning(StartMoney)), Json);
            _wallet.SetNewGame();
            _saves = new FakeSaveService { IsLoaded = true };
            _trophies = Create();
            _won = new List<CupWonInfo>();
            _trophies.Won += _won.Add;
        }

        [Test]
        public void AddUnit_ReachesEachStep_GivesTheCupAndItsRewardOnce()
        {
            Sell(Noodle, 4);
            Assert.AreEqual((Cup.None, 0), (_trophies.CupOf(Noodle), _won.Count));

            Sell(Noodle, 1);
            Assert.AreEqual(Cup.Bronze, _trophies.CupOf(Noodle));
            Assert.AreEqual(StartMoney + 50, _wallet.Balance);

            Sell(Noodle, 5);
            Assert.AreEqual(Cup.Silver, _trophies.CupOf(Noodle));
            Sell(Noodle, 100);

            Assert.AreEqual(Cup.Gold, _trophies.CupOf(Noodle));
            Assert.AreEqual(3, _won.Count);
            Assert.AreEqual((Noodle, Cup.Gold, 500, 500), (_won[2].GoodId, _won[2].Cup, _won[2].Reward, _won[2].Added));
            Assert.AreEqual(StartMoney + 50 + 150 + 500, _wallet.Balance);
        }

        [Test]
        public void AddUnit_OtherGoods_CountOnTheirOwn()
        {
            Sell(Noodle, 5);
            Sell(Soda, 4);

            Assert.AreEqual((Cup.Bronze, Cup.None), (_trophies.CupOf(Noodle), _trophies.CupOf(Soda)));
            Assert.AreEqual((5, 4, 0), (_trophies.SoldOf(Noodle), _trophies.SoldOf(Soda), _trophies.SoldOf(null)));
        }

        [Test]
        public void TryRestore_WhatWasCaptured_KeepsTheCupsAndPaysNothing()
        {
            Sell(Noodle, 9);
            Sell("good_of_a_later_version", 3);
            int balance = _wallet.Balance;

            Trophies loaded = Create();
            loaded.Won += _ => Assert.Fail("The cup was won long ago");
            Assert.IsTrue(loaded.TryRestore(_trophies.Capture(), new LoadReport()));

            Assert.AreEqual((9, Cup.Bronze), (loaded.SoldOf(Noodle), loaded.CupOf(Noodle)));
            Assert.AreEqual(3, loaded.SoldOf("good_of_a_later_version"));
            Assert.AreEqual(balance, _wallet.Balance);
        }

        [TestCase("{}")]
        [TestCase("{\"v\":2,\"goods\":[],\"sold\":[]}")]
        [TestCase("{\"v\":1,\"goods\":[\"good_noodle\"],\"sold\":[]}")]
        [TestCase("no JSON")]
        public void TryRestore_NotItsOwnText_SaysSo(string json) =>
            Assert.IsFalse(_trophies.TryRestore(json, new LoadReport()));

        [Test]
        public void SetNewGame_AfterCups_HasNone()
        {
            Sell(Noodle, 20);

            _trophies.SetNewGame();

            Assert.AreEqual((0, Cup.None), (_trophies.SoldOf(Noodle), _trophies.CupOf(Noodle)));
        }

        [Test]
        public void Check_StepsInTheWrongOrder_IsAnError()
        {
            var problems = new List<DataProblem>();
            TrophyTuning.Check(new TrophyTuning(new[] { 50, 40, 1000 }, new[] { 1, 2, 3 }), "cups", problems);
            Assert.IsTrue(problems.Exists(problem => problem.Severity == Severity.Error));

            problems.Clear();
            TrophyTuning.Check(new TrophyTuning(new[] { 50 }, new[] { 1 }), "cups", problems);
            Assert.AreEqual(1, problems.Count);

            problems.Clear();
            TrophyTuning.Check(new TrophyTuning(new[] { 50, 250, 1000 }, new[] { 50, 150, 500 }), "cups", problems);
            Assert.IsEmpty(problems);
        }

        private Trophies Create() => new Trophies(
            _wallet, _saves, new FakeTuned<TrophyTuning>(new TrophyTuning(new[] { 5, 10, 20 }, new[] { 50, 150, 500 })), Json);

        private void Sell(string goodId, int units)
        {
            for (int i = 0; i < units; i++) _trophies.Add(goodId);
        }
    }
}
