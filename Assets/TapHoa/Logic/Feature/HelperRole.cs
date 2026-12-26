namespace TapHoa.Logic.Feature
{
    /// <summary>What somebody of the alley does in the shop. Rules: design/gdd/helpers.md.</summary>
    /// <example><code>HelperDef stocker = helpers.At(HelperRole.Shelves);</code></example>
    public enum HelperRole : byte
    {
        /// <summary>Sits in front of the shop.</summary>
        Resting,

        /// <summary>Serves the guests who pay.</summary>
        Counter,

        /// <summary>Carries the boxes from the door and fills the shelves.</summary>
        Shelves,

        /// <summary>Orders what is running out.</summary>
        Orders,

        /// <summary>Sweeps the floor.</summary>
        Floor,
    }
}
