using System;
using System.Collections.Generic;
using System.Linq;
using TapHoa.Logic.Presentation;

namespace TapHoa.Tests.EditMode.Fakes
{
    /// <summary>A photo folder in memory. A file that is null cannot be read.</summary>
    /// <example><code>storage.Files.Add("photo_1_1.jpg", new byte[1]);</code></example>
    public sealed class FakePhotoStorage : IPhotoStorage
    {
        private string _name;
        private Func<byte[]> _makePicture;

        /// <summary>The files, by name.</summary>
        public Dictionary<string, byte[]> Files { get; } = new Dictionary<string, byte[]>();

        /// <summary>What goes wrong with every write, or null.</summary>
        public string Problem { get; set; }

        /// <summary>True for writes that do not end yet.</summary>
        public bool IsSlow { get; set; }

        /// <inheritdoc/>
        public bool IsWriting => _makePicture != null;

        /// <inheritdoc/>
        public IReadOnlyList<string> ListNames() => Files.Keys.ToArray();

        /// <inheritdoc/>
        public void BeginWrite(string name, Func<byte[]> makePicture)
        {
            _name = name;
            _makePicture = makePicture;
        }

        /// <inheritdoc/>
        public bool TryTakeResult(out string problem)
        {
            problem = null;
            if (!IsWriting || IsSlow) return false;

            problem = Problem;
            if (problem == null) Files.Add(_name, _makePicture());
            _makePicture = null;
            return true;
        }

        /// <inheritdoc/>
        public bool TryRead(string name, out byte[] picture) =>
            Files.TryGetValue(name, out picture) && picture != null;

        /// <inheritdoc/>
        public void Delete(string name) => Files.Remove(name);
    }

    /// <summary>Numbers of the photos for tests.</summary>
    /// <example><code>PhotoTuning numbers = PhotoSamples.Numbers(thumbTime: 3f);</code></example>
    public static class PhotoSamples
    {
        /// <summary>Returns the numbers of the design, except for those given.</summary>
        public static PhotoTuning Numbers(float thumbTime = 6f) => new PhotoTuning(7, 85, 50f, thumbTime);
    }
}
