using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    /// <summary>A one-line question. Enter accepts, Esc cancels.</summary>
    public sealed class PromptView : View {
        private readonly string _question;
        private readonly Func<string, ITuiHost, Task> _accepted;
        private readonly bool _masked;
        private string _value;

        public PromptView(string title, string question, Func<string, ITuiHost, Task> accepted, string initial = "", bool masked = false) {
            Title = title;
            _question = question;
            _accepted = accepted;
            _value = initial;
            _masked = masked;
        }

        public override string Title { get; }

        public override string Hints => "Enter accept · Esc cancel";

        public override void Draw(Canvas canvas, TuiPalette palette) {
            canvas.Text(2, 1, _question, palette.Normal);
            var shown = _masked ? new string('•', _value.Length) : _value;
            canvas.Fit(2, 3, Math.Max(10, canvas.Width - 4), shown + "▏", palette.Input);
        }

        public override async Task HandleKeyAsync(Key key, ITuiHost host) {
            if (key.Code == KeyCode.Escape) {
                host.Pop();
            } else if (key.Code == KeyCode.Enter) {
                host.Pop();
                await _accepted(_value.Trim(), host);
            } else if (key.Code == KeyCode.Backspace && _value.Length > 0) {
                _value = _value[..^1];
            } else if (key.Code == KeyCode.Character && !key.Ctrl) {
                _value += key.Text;
            }
        }
    }
}
