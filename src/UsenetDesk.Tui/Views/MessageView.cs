using UsenetDesk.Core.Api;
using UsenetDesk.Core.Text;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Compose;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    public sealed class MessageView : View {
        private readonly Guid _articleId;
        private ArticleContentDto? _article;
        private int _top;
        private int _height = 10;

        public MessageView(Guid articleId) {
            _articleId = articleId;
        }

        public override string Title => _article is null ? "Message" : TextSanitizer.ForSingleLine(_article.Subject);

        public override string Hints => "Space/PageDown scroll · b/PageUp back · a attachments · r reply · Esc back";

        public override async Task ShownAsync(ITuiHost host) {
            if (_article is not null) {
                return;
            }

            _article = await host.Backend.GetArticleAsync(_articleId, CancellationToken.None);
            await host.Backend.MarkReadAsync([_articleId], true, CancellationToken.None);
        }

        public override void Draw(Canvas canvas, TuiPalette palette) {
            _height = canvas.Height;
            if (_article is null) {
                canvas.Text(2, 1, "This message could not be loaded.", palette.Muted);
                return;
            }

            var lines = BuildLines(canvas.Width - 2);
            _top = Math.Clamp(_top, 0, Math.Max(0, lines.Count - canvas.Height));
            for (var row = 0; row < canvas.Height && _top + row < lines.Count; row++) {
                var (text, kind) = lines[_top + row];
                var style = kind switch {
                    LineKind.Header => palette.Muted,
                    LineKind.Quote => palette.Quote,
                    LineKind.Rule => palette.Border,
                    _ => palette.Normal,
                };
                canvas.Text(1, row, text, style);
            }
        }

        public override async Task HandleKeyAsync(Key key, ITuiHost host) {
            if (key.Code == KeyCode.Escape || key.Is('q')) {
                host.Pop();
            } else if (key.Code is KeyCode.PageDown || key.Is(' ')) {
                _top += _height - 1;
            } else if (key.Code is KeyCode.PageUp || key.Is('b')) {
                _top = Math.Max(0, _top - (_height - 1));
            } else if (key.Code == KeyCode.Down || key.Is('j')) {
                _top++;
            } else if (key.Code == KeyCode.Up || key.Is('k')) {
                _top = Math.Max(0, _top - 1);
            } else if (key.Is('a') && _article is not null) {
                host.Push(new AttachmentListView(_article));
            } else if (key.Is('r')) {
                await ComposeFlow.StartAsync(host, ct => host.Backend.ReplyAsync(_articleId, ct));
            }
        }

        private List<(string Text, LineKind Kind)> BuildLines(int width) {
            var article = _article!;
            var lines = new List<(string, LineKind)> {
                ($"From:       {TextSanitizer.ForSingleLine(article.From)}", LineKind.Header),
                ($"Date:       {article.Date.LocalDateTime:yyyy-MM-dd HH:mm}", LineKind.Header),
                ($"Newsgroups: {TextSanitizer.ForSingleLine(article.Newsgroups)}", LineKind.Header),
                ($"Subject:    {TextSanitizer.ForSingleLine(article.Subject)}", LineKind.Header),
            };
            if (article.Attachments.Count > 0) {
                lines.Add(($"Attachments: {article.Attachments.Count} (press a)", LineKind.Header));
            }

            lines.Add((new string('─', Math.Max(1, width)), LineKind.Rule));
            foreach (var line in TextWrapper.Wrap(TextSanitizer.ForDisplay(article.Body), width)) {
                lines.Add((line, line.StartsWith('>') ? LineKind.Quote : LineKind.Body));
            }

            return lines;
        }
    }
}
