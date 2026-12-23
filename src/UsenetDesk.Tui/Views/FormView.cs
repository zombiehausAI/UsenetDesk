using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    /// <summary>Several labelled fields. Enter moves to the next one and submits from the last; Esc abandons the form.</summary>
    public sealed class FormView : View {
        private readonly string _intro;
        private readonly Func<IReadOnlyList<FormField>, ITuiHost, Task<bool>> _submitted;
        private int _focus;

        public FormView(string title, string intro, IReadOnlyList<FormField> fields, Func<IReadOnlyList<FormField>, ITuiHost, Task<bool>> submitted) {
            Title = title;
            _intro = intro;
            Fields = fields;
            _submitted = submitted;
        }

        public IReadOnlyList<FormField> Fields { get; }

        public override string Title { get; }

        public override string Hints => "Tab next · Shift+Tab back · Enter next/finish · Esc cancel";

        public override void Draw(Canvas canvas, TuiPalette palette) {
            canvas.Text(2, 0, _intro, palette.Muted);
            var width = Fields.Max(f => f.Label.Length) + 2;
            for (var i = 0; i < Fields.Count; i++) {
                var field = Fields[i];
                var row = 2 + (i * 2);
                canvas.Text(2, row, field.Label, palette.Normal);
                var shown = field.Masked ? new string('•', field.Value.Length) : field.Value;
                var focused = i == _focus;
                canvas.Fit(2 + width, row, Math.Max(10, canvas.Width - width - 4), shown + (focused ? "▏" : string.Empty), focused ? palette.Selected : palette.Input);
                if (focused && field.Hint.Length > 0) {
                    canvas.Text(2 + width, row + 1, field.Hint, palette.Muted);
                }
            }
        }

        public override async Task HandleKeyAsync(Key key, ITuiHost host) {
            var field = Fields[_focus];
            switch (key.Code) {
                case KeyCode.Escape:
                    host.Pop();
                    break;
                case KeyCode.Tab or KeyCode.Down:
                    _focus = Math.Min(Fields.Count - 1, _focus + 1);
                    break;
                case KeyCode.BackTab or KeyCode.Up:
                    _focus = Math.Max(0, _focus - 1);
                    break;
                case KeyCode.Enter when _focus < Fields.Count - 1:
                    _focus++;
                    break;
                case KeyCode.Enter:
                    if (await _submitted(Fields, host)) {
                        host.Pop();
                    }

                    break;
                case KeyCode.Backspace when field.Value.Length > 0:
                    field.Value = field.Value[..^1];
                    break;
                case KeyCode.Character when !key.Ctrl:
                    field.Value += key.Text;
                    break;
                default:
                    break;
            }
        }
    }
}
