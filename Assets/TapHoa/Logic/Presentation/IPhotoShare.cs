namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Puts a photo into the gallery of the device and opens the list of apps to send it with. Rules:
    /// design/gdd/shop-photo.md, core rules 13 to 15. Main thread only.
    /// </summary>
    /// <example><code>if (share.IsSupported) share.TryShare(photo.Name, picture);</code></example>
    public interface IPhotoShare
    {
        /// <summary>False on a device where this needs a permission, and in the editor.</summary>
        bool IsSupported { get; }

        /// <summary>
        /// Saves and shares. A photo shared before in this session is not saved again. Returns false, and leaves nothing
        /// behind, when it fails.
        /// </summary>
        bool TryShare(string name, byte[] picture);
    }
}
