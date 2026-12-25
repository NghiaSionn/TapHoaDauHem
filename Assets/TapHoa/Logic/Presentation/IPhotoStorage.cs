using System;
using System.Collections.Generic;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// The folder of the photos. No method throws for a file error: the game goes on without the photo. Rules:
    /// design/gdd/shop-photo.md, core rules 6 to 8. Main thread only; it owns the writing thread.
    /// </summary>
    /// <example><code>storage.BeginWrite(photo.Name, () => encoder.Encode(pixels));</code></example>
    public interface IPhotoStorage
    {
        /// <summary>Whether a write is still running.</summary>
        bool IsWriting { get; }

        /// <summary>Returns the names of all files in the folder, also of files that are no photos.</summary>
        IReadOnlyList<string> ListNames();

        /// <summary>Makes the picture and writes it, both on the writing thread. Only one write may run at a time.</summary>
        void BeginWrite(string name, Func<byte[]> makePicture);

        /// <summary>
        /// Returns true once for each write that ended. <paramref name="problem"/> is null when the whole file is there.
        /// </summary>
        bool TryTakeResult(out string problem);

        /// <summary>Reads a whole file. False when that fails.</summary>
        bool TryRead(string name, out byte[] picture);

        /// <summary>Deletes a file. Does nothing when it is not there.</summary>
        void Delete(string name);
    }
}
