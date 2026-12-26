using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TapHoa.Game.App;
using TapHoa.Game.Data;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;
using TapHoa.Tests.EditMode.Fakes;
using UnityEditor;

namespace TapHoa.Tests.EditMode.Feature
{
    /// <summary>The festivals of the real calendar. AC-FES-01 to 06.</summary>
    public class FestivalsTests
    {
        private const string Seeds = "good_melon_seed", Mooncake = "good_mooncake", Noodle = "good_noodle";
        private const int StartMoney = 60, Gift = 100;

        private static readonly IJson Json = new JsonUtilityJson();

        private readonly List<CelebratedInfo> _days = new List<CelebratedInfo>();
        private FakeWallClock _clock;
        private FakeSaveService _saves;
        private Wallet _wallet;

        [SetUp]
        public void SetUp()
        {
            _days.Clear();
            _clock = new FakeWallClock();
            _saves = new FakeSaveService { IsLoaded = true };
            _wallet = new Wallet(new FakeLog(), new FakeTuned<MoneyTuning>(new MoneyTuning(StartMoney)), Json);
            _wallet.SetNewGame();
        }

        // AC-FES-01: ten days before, and seven days after Tết.
        [TestCase("2027-01-26", Festival.None)]
        [TestCase("2027-01-27", Festival.Tet)]
        [TestCase("2027-02-06", Festival.Tet)]
        [TestCase("2027-02-13", Festival.Tet)]
        [TestCase("2027-02-14", Festival.None)]
        [TestCase("2027-09-04", Festival.None)]
        [TestCase("2027-09-05", Festival.MidAutumn)]
        [TestCase("2027-09-15", Festival.MidAutumn)]
        [TestCase("2027-09-16", Festival.None)]
        public void Today_EachDay_FollowsTheCalendar(string day, Festival expected)
        {
            SetDay(day);

            Assert.AreEqual(expected, Create().Today);
        }

        // AC-FES-01: midnight is the one of Vietnam.
        [TestCase(16, 59, Festival.None)]
        [TestCase(17, 0, Festival.Tet)]
        public void Today_MidnightInVietnam_BeginsTheFestival(int hour, int minute, Festival expected)
        {
            _clock.UtcNow = new DateTime(2027, 1, 26, hour, minute, 0, DateTimeKind.Utc);

            Assert.AreEqual(expected, Create().Today);
        }

        // AC-FES-02 and 03
        [Test]
        public void Tick_FestivalDay_BringsOneGiftAndTheNextDayAnother()
        {
            SetDay("2027-02-06");
            Festivals festivals = Create();

            festivals.Tick();
            festivals.Tick();
            Assert.AreEqual((1, StartMoney + Gift), (_days.Count, _wallet.Balance));
            Assert.AreEqual(Festival.Tet, _days[0].Festival);

            // Closed and opened again on the same day.
            Festivals again = Create();
            Assert.IsTrue(again.TryRestore(festivals.Capture(), new LoadReport()));
            again.Tick();
            Assert.AreEqual(1, _days.Count);
            SetDay("2027-02-07");
            again.Tick();
            Assert.AreEqual((2, StartMoney + 2 * Gift), (_days.Count, _wallet.Balance));

            // The clock of the phone goes back.
            SetDay("2027-02-05");
            again.Tick();
            Assert.AreEqual(2, _days.Count);
        }

        [Test]
        public void Tick_OrdinaryDayOrNotLoaded_BringsNothing()
        {
            Festivals festivals = Create();
            festivals.Tick();
            SetDay("2027-02-06");
            _saves.IsLoaded = false;
            festivals.Tick();

            CollectionAssert.IsEmpty(_days);
        }

        // AC-FES-04
        [Test]
        public void PullOf_GoodsOfTheFestival_IsHigherOnlyThen()
        {
            Assert.AreEqual((1f, 1f), (Create().PullOf(Seeds), Create().PullOf(Mooncake)));
            SetDay("2027-02-06");
            Assert.AreEqual((2f, 1f, 1f), (Create().PullOf(Seeds), Create().PullOf(Mooncake), Create().PullOf(Noodle)));
            SetDay("2027-09-15");
            Assert.AreEqual((1f, 2f), (Create().PullOf(Seeds), Create().PullOf(Mooncake)));
        }

        // AC-FES-05
        [Test]
        public void Asset_Calendar_HasBothFestivalsOfTheNextTenYears()
        {
            string path = AssetDatabase.FindAssets("t:FestivalTuningAsset").Select(AssetDatabase.GUIDToAssetPath).Single();
            FestivalTuning tuning = AssetDatabase.LoadAssetAtPath<FestivalTuningAsset>(path).Read();
            var problems = new List<DataProblem>();
            FestivalTuning.Check(tuning, path, problems);
            CollectionAssert.IsEmpty(problems);

            for (int year = 2027; year <= 2036; year++)
            {
                Festival[] days = Enumerable.Range(0, 365)
                    .Select(day => tuning.At(new DateTime(year, 1, 1).AddDays(day))).ToArray();
                Assert.AreEqual(18, days.Count(day => day == Festival.Tet), $"Tết {year}");
                Assert.AreEqual(11, days.Count(day => day == Festival.MidAutumn), $"Trung thu {year}");
            }
        }

        [Test]
        public void Check_WrongDateAndNumbers_AreReported()
        {
            var problems = new List<DataProblem>();

            FestivalTuning.Check(
                new FestivalTuning(new[] { new FestivalDay(Festival.Tet, "06/02/2027") }, -1, -1, -1, 0f, null, null),
                "festivals", problems);

            Assert.AreEqual(5, problems.Count);
        }

        private Festivals Create()
        {
            var tuning = new FestivalTuning(
                new[] { new FestivalDay(Festival.Tet, "2027-02-06"), new FestivalDay(Festival.MidAutumn, "2027-09-15") },
                10, 7, Gift, 2f, new[] { Seeds }, new[] { Mooncake });
            var festivals = new Festivals(_clock, _wallet, _saves, new FakeTuned<FestivalTuning>(tuning), Json);
            festivals.Celebrated += _days.Add;
            return festivals;
        }

        // Noon in Vietnam.
        private void SetDay(string day) => _clock.UtcNow =
            DateTime.SpecifyKind(DateTime.ParseExact(day, "yyyy-MM-dd", null), DateTimeKind.Utc).AddHours(5);
    }
}
