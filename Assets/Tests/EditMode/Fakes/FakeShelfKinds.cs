using System.Collections.Generic;
using TapHoa.Logic.Feature;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>The test says what each shelf is. The chances are those of the test, too.</summary>
    internal sealed class FakeShelfKinds : IShelfKinds
    {
        private readonly Dictionary<string, ShelfKind> _kinds = new Dictionary<string, ShelfKind>();

        public float More { get; set; } = 0.5f;

        public float Pull { get; set; } = 3f;

        public float Jar { get; set; } = 0.25f;

        public int Saving { get; set; } = 1;

        public FakeShelfKinds Set(string goodId, ShelfKind kind)
        {
            _kinds[goodId] = kind;
            return this;
        }

        public ShelfKind KindOf(string goodId) => _kinds.TryGetValue(goodId, out ShelfKind kind) ? kind : ShelfKind.Wood;

        public float MoreChanceOf(string goodId) => KindOf(goodId) == ShelfKind.IceBox ? More : 0f;

        public float PullOf(string goodId) => KindOf(goodId) == ShelfKind.Hanging ? Pull : 1f;

        public float CounterChanceOf(string goodId) => KindOf(goodId) == ShelfKind.CandyJar ? Jar : 0f;

        public int ExtraPriceOf(string goodId) => KindOf(goodId) == ShelfKind.Bakery ? 1 : 0;

        public int SavingOf(string goodId) => KindOf(goodId) == ShelfKind.Pallet ? Saving : 0;
    }
}
