namespace TapHoa.Logic.Foundation
{
    /// <summary>
    /// Takes the free box that gets a stuck shop going again. The ordering system implements it and decides how
    /// many units the box has and where it goes. Rules: ADR-0009, section 7. Main thread only.
    /// </summary>
    /// <example><code>giftBoxSink.GiveBox("good_candy");</code></example>
    public interface IGiftBoxSink
    {
        /// <summary>Gives the shop one box of these goods for free.</summary>
        /// <example><code>giftBoxSink.GiveBox(cheapest.Id);</code></example>
        void GiveBox(string goodId);
    }
}
