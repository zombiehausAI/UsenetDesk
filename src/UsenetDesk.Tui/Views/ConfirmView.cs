using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    /// <summary>A yes/no question. Only an explicit y confirms; Enter alone never does, so a stray key cannot post or delete.</summary>
    public sealed class ConfirmView : View {
        private readonly IReadOnlyList<string> _lines;
        private readonly Func<ITuiHost, Task> _confirmed;

        public ConfirmView(string title, IReadOnlyList<string> lines, Func<ITuiHost, Task> confirmed) {
            Title = title;
            _lines = lines;
            _confirmed = confirmed;
        }

        public override string Title { get; }

        public override string Hints => "y yes · n or Esc no";

        public override void Draw(Canvas canvas, TuiPalette palette) {
            for (var i = 0; i < _lines.Count; i++) {
                canvas.Text(2, 1 + i, _lines[i], palette.Normal);
            }
        }

        public override async Task HandleKeyAsync(Key key, ITuiHost host) {
            if (key.Is('y')) {
                host.Pop();
                await _confirmed(host);
            } else if (key.Is('n') || key.Code == KeyCode.Escape) {
                host.Pop();
            }
        }
    }
}
