namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Keeps the times of the last reloads after a fault, outside the save file: they must outlive the scene, and
    /// the save file may be what fails. Rules: ADR-0004, section 7. Main thread only.
    /// </summary>
    /// <example><code>string text = times.Read();</code></example>
    public interface IReloadTimes
    {
        /// <summary>The text of the last <see cref="TryWrite"/>, or an empty text.</summary>
        string Read();

        /// <summary>Stores <paramref name="text"/> before it returns. False when the device refused.</summary>
        bool TryWrite(string text);
    }
}
