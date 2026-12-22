using TapHoa.Logic.Foundation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>
    /// Builds item data that passes every check with no warning. A test then breaks only what it is about.
    /// </summary>
    /// <example><code>
    /// GoodSource noodle = CatalogSamples.Good("good_noodle");
    /// noodle.HasIcon = false;
    /// </code></example>
    public static class CatalogSamples
    {
        /// <summary>Returns new valid goods with this ID.</summary>
        public static GoodSource Good(string id) => new GoodSource
        {
            Id = id,
            ShortName = "Mì",
            BuyPrice = 3,
            SellPrice = 5,
            UnitsPerBox = 6,
            HasIcon = true,
            HasSound = true,
        };

        /// <summary>Returns a new valid decor item with this ID.</summary>
        public static DecorSource Decor(string id) => new DecorSource
        {
            Id = id,
            ShortName = "Ghế",
            BuyPrice = 30,
            Width = 1,
            Depth = 1,
            AllowedCells = PlaceableCells.Floor | PlaceableCells.Alley,
            Layer = DecorLayer.Standing,
            HasIcon = true,
            HasModel = true,
        };
    }
}
