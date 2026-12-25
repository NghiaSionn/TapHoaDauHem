using System;

namespace TapHoa.Logic.Presentation
{
    /// <summary>
    /// Writes money the way people say prices in Vietnam: "60k", "1,2tr", "9,9 tỷ".
    /// Formula: design/gdd/camera-hud.md, money_format. Signature: ADR-0012.
    /// </summary>
    public static class MoneyFormat
    {
        private const int Million = 1_000;
        private const int Billion = 1_000_000;

        /// <summary>
        /// Writes <paramref name="thousands"/> (in thousands of đồng) into <paramref name="buffer"/>
        /// from <paramref name="start"/> and returns how many characters were written.
        /// Rounds down, so it never shows more money than there is. Allocates nothing.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The amount is negative.</exception>
        public static int Write(int thousands, char[] buffer, int start)
        {
            if (thousands < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(thousands));
            }

            int end;
            if (thousands < Million)
            {
                end = WriteInteger(thousands, buffer, start);
                buffer[end++] = 'k';
            }
            else if (thousands < Billion)
            {
                end = WriteTenths(thousands / (Million / 10), buffer, start);
                buffer[end++] = 't';
                buffer[end++] = 'r';
            }
            else
            {
                end = WriteTenths(thousands / (Billion / 10), buffer, start);
                buffer[end++] = ' ';
                buffer[end++] = 't';
                buffer[end++] = 'ỷ';
            }

            return end - start;
        }

        /// <summary>Writes a plain number that is 0 or more, without a unit, and returns how many letters it has.</summary>
        /// <example><code>int length = MoneyFormat.WriteNumber(errands.Done, letters, 0);</code></example>
        public static int WriteNumber(int number, char[] buffer, int start)
        {
            if (number < 0) throw new ArgumentOutOfRangeException(nameof(number));

            return WriteInteger(number, buffer, start) - start;
        }

        // 12 becomes "1,2" and 20 becomes "2".
        private static int WriteTenths(int tenths, char[] buffer, int at)
        {
            at = WriteInteger(tenths / 10, buffer, at);
            int digit = tenths % 10;
            if (digit > 0)
            {
                buffer[at++] = ',';
                buffer[at++] = (char)('0' + digit);
            }

            return at;
        }

        private static int WriteInteger(int value, char[] buffer, int at)
        {
            int divisor = 1;
            while (value / divisor >= 10)
            {
                divisor *= 10;
            }

            for (; divisor > 0; divisor /= 10)
            {
                buffer[at++] = (char)('0' + value / divisor % 10);
            }

            return at;
        }
    }
}
