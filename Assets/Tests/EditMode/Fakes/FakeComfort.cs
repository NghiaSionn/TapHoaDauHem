using TapHoa.Logic.Core;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="IUiComfort"/> that the test sets.</summary>
    /// <example><code>comfort.IsCalm = true;</code></example>
    public sealed class FakeComfort : IUiComfort
    {
        /// <inheritdoc/>
        public bool IsCalm { get; set; }

        /// <inheritdoc/>
        public bool IsBig { get; set; }
    }
}
