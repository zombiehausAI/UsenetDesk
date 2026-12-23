using System.Globalization;
using System.Text;

namespace UsenetDesk.Tui.Rendering {
    /// <summary>How many terminal columns a character takes. Wrong guesses make the screen drift, so this errs towards the common cases.</summary>
    public static class CharWidth {
        public static int Of(Rune rune) {
            var value = rune.Value;
            if (value == 0) {
                return 0;
            }

            var category = Rune.GetUnicodeCategory(rune);
            if (category is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark or UnicodeCategory.Format) {
                return 0;
            }

            return IsWide(value) ? 2 : 1;
        }

        public static int Of(string text) {
            var total = 0;
            foreach (var rune in text.EnumerateRunes()) {
                total += Of(rune);
            }

            return total;
        }

        private static bool IsWide(int v) {
            return (v >= 0x1100 && v <= 0x115F)
                || (v >= 0x2E80 && v <= 0xA4CF)
                || (v >= 0xAC00 && v <= 0xD7A3)
                || (v >= 0xF900 && v <= 0xFAFF)
                || (v >= 0xFE30 && v <= 0xFE6F)
                || (v >= 0xFF00 && v <= 0xFF60)
                || (v >= 0xFFE0 && v <= 0xFFE6)
                || (v >= 0x1F300 && v <= 0x1F64F)
                || (v >= 0x1F900 && v <= 0x1F9FF)
                || (v >= 0x20000 && v <= 0x3FFFD);
        }
    }
}
