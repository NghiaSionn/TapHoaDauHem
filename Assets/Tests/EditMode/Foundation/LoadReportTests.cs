using NUnit.Framework;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Foundation
{
    /// <summary>AC-4 of app-shell story 004. The amounts are the AC-15 example in architecture.md.</summary>
    public class LoadReportTests
    {
        private const int ChairPrice = 90;
        private const int TeaValue = 6;

        [Test]
        public void Totals_NewReport_AreZero()
        {
            var report = new LoadReport();

            AssertTotals(report, refund: 0, loadedDecor: 0, keptDecor: 0);
        }

        [Test]
        public void Totals_SeveralAdds_AreSummed()
        {
            var report = new LoadReport();

            report.AddRefund(ChairPrice);
            report.AddRefund(TeaValue);
            report.AddLoadedDecorValue(ChairPrice);
            report.AddKeptDecorValue(0);

            AssertTotals(report, refund: ChairPrice + TeaValue, loadedDecor: ChairPrice, keptDecor: 0);
        }

        [Test]
        public void AddRefund_Twice_SumsOnlyRefund()
        {
            var report = new LoadReport();

            report.AddRefund(ChairPrice);
            report.AddRefund(TeaValue);

            AssertTotals(report, refund: ChairPrice + TeaValue, loadedDecor: 0, keptDecor: 0);
        }

        [Test]
        public void AddLoadedDecorValue_Twice_SumsOnlyLoadedDecorValue()
        {
            var report = new LoadReport();

            report.AddLoadedDecorValue(ChairPrice);
            report.AddLoadedDecorValue(TeaValue);

            AssertTotals(report, refund: 0, loadedDecor: ChairPrice + TeaValue, keptDecor: 0);
        }

        [Test]
        public void AddKeptDecorValue_Twice_SumsOnlyKeptDecorValue()
        {
            var report = new LoadReport();

            report.AddKeptDecorValue(ChairPrice);
            report.AddKeptDecorValue(TeaValue);

            AssertTotals(report, refund: 0, loadedDecor: 0, keptDecor: ChairPrice + TeaValue);
        }

        private static void AssertTotals(LoadReport report, int refund, int loadedDecor, int keptDecor)
        {
            Assert.AreEqual(refund, report.Refund);
            Assert.AreEqual(loadedDecor, report.LoadedDecorValue);
            Assert.AreEqual(keptDecor, report.KeptDecorValue);
        }
    }
}
