namespace TapHoa.Game.Data
{
    /// <summary>
    /// Pattern on the tape of a box, which tells kinds of goods apart without colour. Rules:
    /// design/gdd/item-catalog.md.
    /// </summary>
    /// <example><code>bool isDotted = good.TapePattern == TapePattern.Dots;</code></example>
    public enum TapePattern
    {
        /// <summary>One flat colour.</summary>
        Plain,

        /// <summary>Polka dots.</summary>
        Dots,

        /// <summary>Stripes.</summary>
        Stripes,
    }
}
