using System.Text;

namespace TapHoa.Logic.Feature
{
    /// <summary>What the player may write on the sign. Rules: design/gdd/shop-look.md, rules 5 to 7.</summary>
    /// <example><code>string name = ShopName.Clean("  tiệm  cô ba "); // "TIỆM CÔ BA"</code></example>
    public static class ShopName
    {
        /// <summary>The name of a new shop.</summary>
        public const string Default = "TẠP HÓA ĐẦU HẺM";

        /// <summary>A longer name is cut. The sign has room for this many letters.</summary>
        public const int MaxLength = 16;

        /// <summary>Every sign that can stand on the board. The font must have them all.</summary>
        public const string Allowed =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 &-.ĐĂÂÊÔƠƯÁÀẢÃẠẮẰẲẴẶẤẦẨẪẬÉÈẺẼẸẾỀỂỄỆÍÌỈĨỊÓÒỎÕỌỐỒỔỖỘỚỜỞỠỢÚÙỦŨỤỨỪỬỮỰÝỲỶỸỴ";

        /// <summary>Capital letters, without unknown signs and without spare spaces. Empty when nothing is left.</summary>
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var clean = new StringBuilder(MaxLength);
            foreach (char letter in Composed(text).ToUpperInvariant())
            {
                if (clean.Length == MaxLength) break;
                if (Allowed.IndexOf(letter) < 0) continue;
                if (letter == ' ' && (clean.Length == 0 || clean[clean.Length - 1] == ' ')) continue;

                clean.Append(letter);
            }

            return clean.ToString().TrimEnd();
        }

        // Some keyboards write a letter and its accents apart. Half of an emoji makes Normalize throw.
        private static string Composed(string text)
        {
            var whole = new StringBuilder(text.Length);
            foreach (char letter in text)
            {
                if (!char.IsSurrogate(letter)) whole.Append(letter);
            }

            return whole.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
