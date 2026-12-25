using System;
using System.Globalization;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// One photo of the shop. Everything about it is in the name of its file, such as photo_1798200000000_12.jpg. Rules:
    /// design/gdd/shop-photo.md, core rule 7. Immutable.
    /// </summary>
    /// <example><code>if (PhotoFile.TryParse(name, out PhotoFile photo)) photos.Add(photo);</code></example>
    public readonly struct PhotoFile : IEquatable<PhotoFile>
    {
        private const string Prefix = "photo_";
        private const string Ending = ".jpg";

        /// <summary>When it was taken: milliseconds since 1970, UTC. No two photos have the same.</summary>
        public readonly long Taken;

        /// <summary>The day of the shop, from 1.</summary>
        public readonly int Day;

        /// <summary>Names a photo.</summary>
        public PhotoFile(long taken, int day)
        {
            Taken = taken;
            Day = day;
        }

        /// <summary>The name of the file, without its folder.</summary>
        public string Name => string.Format(CultureInfo.InvariantCulture, "{0}{1}_{2}{3}", Prefix, Taken, Day, Ending);

        /// <summary>Reads the name of a file. False for every name that the game would not have written itself.</summary>
        public static bool TryParse(string name, out PhotoFile photo)
        {
            photo = default;
            if (name == null || !name.StartsWith(Prefix, StringComparison.Ordinal)
                || !name.EndsWith(Ending, StringComparison.Ordinal)
                || name.Length <= Prefix.Length + Ending.Length)
            {
                return false;
            }

            string[] parts = name.Substring(Prefix.Length, name.Length - Prefix.Length - Ending.Length).Split('_');
            if (parts.Length != 2
                || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out long taken)
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int day))
            {
                return false;
            }

            // A name with zeros in front would be another file than the one of Name.
            var read = new PhotoFile(taken, day);
            if (read.Name != name) return false;

            photo = read;
            return true;
        }

        /// <inheritdoc/>
        public bool Equals(PhotoFile other) => Taken == other.Taken && Day == other.Day;

        /// <inheritdoc/>
        public override bool Equals(object obj) => obj is PhotoFile other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => Taken.GetHashCode();
    }
}
