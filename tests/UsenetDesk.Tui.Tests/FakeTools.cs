using UsenetDesk.Tui.App;

namespace UsenetDesk.Tui.Tests {
    internal sealed class FakeTools : IExternalTools {
        /// <summary>What the "editor" does to the file; null leaves it untouched.</summary>
        public Func<string, string>? Edit { get; set; }

        public bool EditorAvailable { get; set; } = true;

        public List<string> Opened { get; } = [];

        public async Task<bool> EditAsync(string path, CancellationToken cancellationToken) {
            if (!EditorAvailable) {
                return false;
            }

            if (Edit is not null) {
                await File.WriteAllTextAsync(path, Edit(await File.ReadAllTextAsync(path, cancellationToken)), cancellationToken);
            }

            return true;
        }

        public bool Open(string path) {
            Opened.Add(path);
            return true;
        }
    }
}
