using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.EditMode.Presentation
{
    /// <summary>The number in the money pill and the "+N" on their way. design/gdd/camera-hud.md, H2 and H3.</summary>
    public class MoneyDisplayTests
    {
        private const double Frame = 1d / 30d;

        private MoneyDisplay _display;
        private double _now;
        private int _balance;
        private int _arrived;

        [SetUp]
        public void SetUp()
        {
            _display = new MoneyDisplay(HudRig.Tuning());
            _display.Arrived += () => _arrived++;
            _now = 100d;
            _arrived = 0;
        }

        // AC-HUD-02.
        [Test]
        public void Tick_MoneyGoesUp_CountsFastThenSlowly()
        {
            Start(60);
            _balance = 75;
            Tick(0d);
            Assert.AreEqual(60, _display.Shown);
            Assert.AreEqual(_now, _display.BouncedAt);

            Tick(0.2d);
            Assert.AreEqual(73, _display.Shown);
            Tick(0.2d);
            Assert.AreEqual(75, _display.Shown);
        }

        [Test]
        public void Tick_MoneyGoesUpAgainWhileCounting_CountsFromTheShownNumber()
        {
            Start(60);
            _balance = 75;
            Tick(0d);
            Tick(0.2d);

            _balance = 175;
            Tick(0d);
            Assert.AreEqual(73, _display.Shown);
            Tick(0.2d);
            Assert.AreEqual(73 + 89, _display.Shown);
            Tick(0.21d);
            Assert.AreEqual(175, _display.Shown);
        }

        [Test]
        public void Tick_MoneyGoesDown_ShowsItAtOnceAndShrinks()
        {
            Start(100);
            _balance = 40;
            Tick(0d);

            Assert.AreEqual(40, _display.Shown);
            Assert.AreEqual(_now, _display.ShrankAt);
            Assert.Less(_display.BouncedAt, 0d);
        }

        [Test]
        public void Reset_ShowsTheNumberWithoutCounting()
        {
            Start(5000);
            Assert.AreEqual(5000, _display.Shown);
            Pay(15);
            Tick(0d);

            _display.Reset(77);
            _balance = 77;
            Tick(0d);

            Assert.AreEqual(77, _display.Shown);
            Assert.IsEmpty(_display.Active);
            Assert.Less(_display.BouncedAt, 0d);
        }

        [Test]
        public void Tick_OnePayment_StandsThenFliesThenArrives()
        {
            Start(60);
            int number = Pay(15);
            Assert.AreEqual(PlusStage.Waiting, _display.Active[0].Stage);

            Tick(0d);
            PlusN plus = _display.Active.Single();
            Assert.AreEqual(number, plus.Number);
            Assert.AreEqual(15, plus.Total);
            Assert.AreEqual(Place, plus.Place);
            Assert.AreEqual(PlusStage.Standing, plus.Stage);
            Assert.AreEqual(60, _display.Shown);
            Assert.Less(_display.BouncedAt, 0d);

            Tick(0.29d);
            Assert.AreEqual(PlusStage.Standing, _display.Active[0].Stage);
            Tick(0.02d);
            Assert.AreEqual(PlusStage.Flying, _display.Active[0].Stage);
            Assert.AreEqual(100.3d, _display.Active[0].Since, 1e-6);
            Tick(0.48d);
            Assert.AreEqual(0, _arrived);
            Assert.AreEqual(60, _display.Shown);

            Tick(0.02d);
            Assert.AreEqual(1, _arrived);
            Assert.IsEmpty(_display.Active);
            Assert.AreEqual(_now, _display.BouncedAt);
            Tick(0.4d);
            Assert.AreEqual(75, _display.Shown);
        }

        // AC-HUD-03.
        [Test]
        public void Tick_ThreePaymentsInOneFrame_AppearOneAfterTheOther()
        {
            Start(60);
            for (int i = 0; i < 3; i++) Pay(10);

            var starts = new List<double>();
            for (int i = 0; i < 60; i++)
            {
                Tick(i == 0 ? 0d : Frame);
                int seen = _display.Active.Count(plus => plus.Stage != PlusStage.Waiting) + _arrived;
                if (seen > starts.Count) starts.Add(_now);
                Assert.AreEqual(starts.Count, seen, "One at a time");
                Assert.LessOrEqual(_display.Shown, _balance);
            }

            Assert.AreEqual(3, starts.Count);
            Assert.GreaterOrEqual(starts[1] - starts[0], 0.1d - 1e-9);
            Assert.GreaterOrEqual(starts[2] - starts[1], 0.1d - 1e-9);
            Assert.AreEqual(3, _arrived);
            Assert.AreEqual(90, _display.Shown);
        }

        // AC-HUD-04.
        [Test]
        public void Tick_PurchaseWhileANumberFlies_LeavesOnlyTheRest()
        {
            Start(100);
            Pay(15);
            Tick(0d);
            Assert.AreEqual(100, _display.Shown);

            _balance -= 60;
            Tick(0.1d);
            Assert.AreEqual(40, _display.Shown);

            Tick(0.8d);
            Tick(0.4d);
            Assert.AreEqual(55, _display.Shown);
        }

        // Money that is still flying can be spent already.
        [Test]
        public void Tick_PurchaseOfMoreThanIsShown_ShowsZeroUntilTheNumberArrives()
        {
            Start(100);
            Pay(15);
            Tick(0d);
            _balance -= 110;
            Tick(0.1d);
            Assert.AreEqual(0, _display.Shown);

            Tick(0.8d);
            Tick(0.4d);
            Assert.AreEqual(5, _display.Shown);
        }

        // AC-HUD-18: the wallet took 9 of the 15.
        [Test]
        public void Tick_WalletIsFull_NeverShowsMoreThanThereIs()
        {
            Start(9_999_990);
            _balance = 9_999_999;
            _display.Add(15, 9, Place);
            Tick(0d);
            Assert.AreEqual(15, _display.Active[0].Total);
            Assert.AreEqual(9_999_990, _display.Shown);

            for (int i = 0; i < 60; i++)
            {
                Tick(Frame);
                Assert.LessOrEqual(_display.Shown, 9_999_999);
                Assert.GreaterOrEqual(_display.Shown, 9_999_990);
            }

            Assert.AreEqual(9_999_999, _display.Shown);

            _display.Add(15, 0, Place);
            for (int i = 0; i < 60; i++) Tick(Frame);
            Assert.AreEqual(2, _arrived, "Also a payment that brought nothing");
        }

        [Test]
        public void Tick_EightPayments_ShowsAtMostSixAtOnce()
        {
            _display = new MoneyDisplay(HudRig.Tuning(standTime: 0.6f, flyTime: 0.8f, plusGap: 0.05f));
            _display.Arrived += () => _arrived++;
            Start(0);
            for (int i = 0; i < 8; i++) Pay(1);

            int most = 0;
            for (int i = 0; i < 200; i++)
            {
                Tick(i == 0 ? 0d : Frame);
                PlusN[] seen = _display.Active.Where(plus => plus.Stage != PlusStage.Waiting).ToArray();
                most = System.Math.Max(most, seen.Length);
                Assert.AreEqual(
                    seen.Length, seen.Select(plus => plus.Number % MoneyDisplay.MostActive).Distinct().Count());
            }

            Assert.AreEqual(MoneyDisplay.MostActive, most);
            Assert.AreEqual(8, _arrived);
            Assert.AreEqual(8, _display.Shown);
        }

        [Test]
        public void PlusPath_StartsSlowlyAndBendsUp()
        {
            var from = new Vector2(1000f, 300f);
            var to = new Vector2(100f, 900f);
            Assert.AreEqual(from, PlusPath.Place(from, to, 200f, 0f));
            Assert.AreEqual(to, PlusPath.Place(from, to, 200f, 1f));

            // Half of the time is a quarter of the way: u = 0.25, and the middle point is (550, 800).
            Vector2 half = PlusPath.Place(from, to, 200f, 0.5f);
            Assert.AreEqual(0.5625f * 1000f + 0.375f * 550f + 0.0625f * 100f, half.X, 0.01f);
            Assert.AreEqual(0.5625f * 300f + 0.375f * 800f + 0.0625f * 900f, half.Y, 0.01f);
        }

        private static Vector2 Place => new Vector2(3f, -2f);

        private void Start(int balance)
        {
            _balance = balance;
            _display.Reset(balance);
            Tick(0d);
        }

        private int Pay(int amount)
        {
            _balance += amount;
            return _display.Add(amount, amount, Place);
        }

        private void Tick(double seconds)
        {
            _now += seconds;
            _display.Tick(_balance, _now);
        }
    }
}
