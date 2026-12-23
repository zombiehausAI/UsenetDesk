using System.Xml.Linq;

namespace UsenetDesk.Architecture.Tests {
    internal static class ProjectFiles {
        public static string RepoRoot() {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "UsenetDesk.slnx"))) {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("UsenetDesk.slnx not found above the test output folder.");
        }

        public static IEnumerable<string> SourceProjects() {
            return Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src"), "*.csproj", SearchOption.AllDirectories);
        }

        public static IReadOnlyList<string> References(string projectFile) {
            return XDocument.Load(projectFile)
                .Descendants("ProjectReference")
                .Select(reference => (string?)reference.Attribute("Include") ?? string.Empty)
                .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))
                .ToList();
        }
    }
}
