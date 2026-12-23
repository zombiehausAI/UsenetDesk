using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Tests {
    /// <summary>A terminal that types a script of keys and remembers every frame it was shown.</summary>
    internal sealed class FakeTerminal : ITerminal {
        private readonly Queue<Key> _keys;

        public FakeTerminal(string script, int width = 100, int height = 24) {
            _keys = new Queue<Key>(KeyScript.Parse(script));
            Width = width;
            Height = height;
        }

        public int Width { get; }

        public int Height { get; }

        public List<string> Frames { get; } = [];

        public string Screen => Frames.Count == 0 ? string.Empty : Frames[^1];

        public string Everything => string.Join('\n', Frames);

        public void Present(ScreenBuffer buffer) {
            Frames.Add(buffer.ToText());
        }

        public Task<Key?> ReadKeyAsync(CancellationToken cancellationToken) {
            return Task.FromResult<Key?>(_keys.Count > 0 ? _keys.Dequeue() : null);
        }

        public Task SuspendAsync(Func<Task> action) {
            return action();
        }
    }
}
