using UsenetDesk.Core.Api;
using UsenetDesk.Core.Text;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Compose;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    /// <summary>Exactly what will be sent, with the checks. Nothing leaves until y is pressed here.</summary>
    public sealed class PostPreviewView : View {
        private readonly DraftDto _draft;
        private readonly PostPreviewDto _preview;
        private int _top;

        public PostPreviewView(DraftDto draft, PostPreviewDto preview) {
            _draft = draft;
            _preview = preview;
        }

        public override string Title => "Preview before posting";

        public override string Hints => _preview.CanSend ? "y send · e edit again · Esc keep draft for later" : "e edit again · Esc keep draft for later";

        public override void Draw(Canvas canvas, TuiPalette palette) {
            var row = 0;
            canvas.Text(1, row++, $"Will be posted through: {(_preview.ServerName.Length > 0 ? _preview.ServerName : "(no server chosen)")}", palette.Normal);
            foreach (var check in _preview.Checks) {
                var style = check.Severity == PostSeverity.Error ? palette.Error : palette.Warning;
                var label = check.Severity == PostSeverity.Error ? "Problem: " : "Note: ";
                canvas.Text(1, row++, Canvas.Truncate(label + TextSanitizer.ForSingleLine(check.Message), canvas.Width - 2), style);
            }

            canvas.Text(1, row++, new string('─', Math.Max(1, canvas.Width - 2)), palette.Border);
            var lines = TextWrapper.Wrap(TextSanitizer.ForDisplay(_preview.ArticleText), canvas.Width - 2);
            var visible = Math.Max(1, canvas.Height - row);
            _top = Math.Clamp(_top, 0, Math.Max(0, lines.Count - visible));
            for (var i = 0; i < visible && _top + i < lines.Count; i++) {
                canvas.Text(1, row + i, lines[_top + i], palette.Normal);
            }
        }

        public override async Task HandleKeyAsync(Key key, ITuiHost host) {
            if (key.Code == KeyCode.Escape || key.Is('q')) {
                host.Pop();
                host.ShowInfo("Draft kept. It is saved and can be posted later.");
            } else if (key.Is('e')) {
                host.Pop();
                await ComposeFlow.EditAsync(host, _draft);
            } else if (key.Is('y') && _preview.CanSend) {
                await SendAsync(host);
            } else if (key.Code == KeyCode.Down) {
                _top++;
            } else if (key.Code == KeyCode.Up) {
                _top = Math.Max(0, _top - 1);
            } else if (key.Code == KeyCode.PageDown) {
                _top += 10;
            } else if (key.Code == KeyCode.PageUp) {
                _top = Math.Max(0, _top - 10);
            }
        }

        private async Task SendAsync(ITuiHost host) {
            PostResultDto? result = null;
            if (await host.RunAsync("Posting…", async ct => result = await host.Backend.SendAsync(_draft.Id, _preview.ServerId, ct)) && result is not null) {
                host.Pop();
                host.ShowInfo(result.AlreadyThere ? $"It had already arrived on {result.ServerName}; nothing was sent twice." : $"Posted through {result.ServerName}.");
            }
        }
    }
}
