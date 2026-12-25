namespace TapHoa.Logic.Core
{
    /// <summary>What the player chose for eyes and balance. Rules: design/gdd/settings.md, rules 4 and 5.</summary>
    /// <example><code>float bob = comfort.IsCalm ? 0f : tuning.BobHeight;</code></example>
    public interface IUiComfort
    {
        /// <summary>Buttons, arrows, sheets and the camera do not bounce or slide.</summary>
        bool IsCalm { get; }

        /// <summary>The whole interface is bigger where the screen has room.</summary>
        bool IsBig { get; }
    }
}
