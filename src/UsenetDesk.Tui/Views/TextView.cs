using UsenetDesk.Core.Text;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    /// <summary>Scrollable read-only text, for help and for the post preview.</summary>
    public sealed class TextView : View {
        private readonly string _text;
        private int _top;
        private int _height = 10;

        public TextView(string title, string text) {
            Title = title;
            _text = TextSanitizer.ForDisplay(text);
        }

        public override string Title { get; }

        public override string Hints => "↑/↓ scroll · Esc or q back";

        public override void Draw(Canvas canvas, TuiPalette palette) {
            _height = canvas.Height;
            var lines = TextWrapper.Wrap(_text, canvas.Width - 2);
            _top = Math.Clamp(_top, 0, Math.Max(0, lines.Count - canvas.Height));
            for (var row = 0; row < canvas.Height && _top + row < lines.Count; row++) {
                canvas.Text(1, row, lines[_top + row], palette.Normal);
            }
        }

        public override Task HandleKeyAsync(Key key, ITuiHost host) {
            switch (key.Code) {
                case KeyCode.Escape:
                    host.Pop();
                    break;
                case KeyCode.Up:
                    _top--;
                    break;
                case KeyCode.Down:
                    _top++;
                    break;
                case KeyCode.PageUp:
                    _top -= _height - 1;
                    break;
                case KeyCode.PageDown:
                    _top += _height - 1;
                    break;
                default:
                    if (key.Is('q')) {
                        host.Pop();
                    } else if (key.Is('k')) {
                        _top--;
                    } else if (key.Is('j')) {
                        _top++;
                    }

                    break;
            }

            _top = Math.Max(0, _top);
            return Task.CompletedTask;
        }
    }
}
