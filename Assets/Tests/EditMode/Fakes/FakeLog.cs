using System.Collections.Generic;
using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>An <see cref="ILog"/> that keeps every message, so a test can check what was logged.</summary>
    /// <example><code>
    /// var log = new FakeLog();
    /// var system = new SomeSystem(log);
    /// Assert.IsEmpty(log.Errors);
    /// </code></example>
    public sealed class FakeLog : ILog
    {
        /// <summary>Texts passed to <see cref="Info"/>, oldest first.</summary>
        public List<string> Infos { get; } = new List<string>();

        /// <summary>Texts passed to <see cref="Warning"/>, oldest first.</summary>
        public List<string> Warnings { get; } = new List<string>();

        /// <summary>Texts passed to <see cref="Error"/>, oldest first.</summary>
        public List<string> Errors { get; } = new List<string>();

        /// <inheritdoc/>
        public void Info(string text) => Infos.Add(text);

        /// <inheritdoc/>
        public void Warning(string text) => Warnings.Add(text);

        /// <inheritdoc/>
        public void Error(string text) => Errors.Add(text);
    }
}
