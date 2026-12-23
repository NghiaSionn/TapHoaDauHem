namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// The part of the wallet that only the save system uses, to correct the decor total after loading.
    /// Rules: design/gdd/money.md, core rule 11; ADR-0009, section 8. Main thread only.
    /// </summary>
    /// <example><code>
    /// int spent = wallet.TryGetSavedDecorSpent(out int saved) ? saved : report.LoadedDecorValue;
    /// </code></example>
    public interface IWalletLoad
    {
        /// <summary>
        /// Gives the decor total of the last load or new game. Later buying and refunds do not change it.
        /// </summary>
        /// <param name="amount">The saved total, 0 when it returns false.</param>
        /// <returns>False when the saved total was missing or out of range, and before any load.</returns>
        /// <example><code>bool isKnown = wallet.TryGetSavedDecorSpent(out int saved);</code></example>
        bool TryGetSavedDecorSpent(out int amount);

        /// <summary>
        /// Replaces <see cref="IWallet.DecorSpent"/>. Raises no event. A negative amount becomes 0 with a warning.
        /// </summary>
        /// <example><code>wallet.SetDecorSpent(report.KeptDecorValue);</code></example>
        void SetDecorSpent(int amount);
    }
}
