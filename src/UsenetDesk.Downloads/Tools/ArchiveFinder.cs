using System.Text.RegularExpressions;

namespace UsenetDesk.Downloads.Tools {
    public static partial class ArchiveFinder {
        [GeneratedRegex(@"\.part0*1\.rar$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
        private static partial Regex FirstRarPart();

        [GeneratedRegex(@"\.part\d+\.rar$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
        private static partial Regex AnyRarPart();

        [GeneratedRegex(@"\.(7z|zip)\.001$|\.001$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
        private static partial Regex FirstSplit();

        [GeneratedRegex(@"\.(r\d{2,3}|part\d+\.rar|rar|7z|zip|\d{3})$|\.(7z|zip)\.\d{3}$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
        private static partial Regex AnyVolume();

        /// <summary>Every file that belongs to an archive, including later volumes, so they can be removed after unpacking.</summary>
        public static IReadOnlyList<string> AllVolumes(string directory) {
            return Directory.GetFiles(directory).Where(path => AnyVolume().IsMatch(Path.GetFileName(path))).ToList();
        }

        /// <summary>The files to hand to 7-Zip: the first volume of each archive, which finds the rest itself.</summary>
        public static IReadOnlyList<string> FirstVolumes(string directory) {
            var result = new List<string>();
            foreach (var path in Directory.GetFiles(directory).OrderBy(p => p, StringComparer.Ordinal)) {
                var name = Path.GetFileName(path);
                if (FirstRarPart().IsMatch(name) || FirstSplit().IsMatch(name)) {
                    result.Add(path);
                } else if (name.EndsWith(".rar", StringComparison.OrdinalIgnoreCase) && !AnyRarPart().IsMatch(name)) {
                    result.Add(path);
                } else if (name.EndsWith(".7z", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) {
                    result.Add(path);
                }
            }

            return result;
        }
    }
}
