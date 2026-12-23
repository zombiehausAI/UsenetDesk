using UsenetDesk.Core.Api;
using UsenetDesk.Core.Text;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Compose;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    public sealed class ThreadListView : ListView<ThreadRow> {
        private const int MaxIndent = 8;
        private readonly GroupDto _group;

        public ThreadListView(GroupDto group) {
            _group = group;
            EmptyMessage = "No messages stored. Press s to fetch them.";
        }

        public override string Title => _group.Name;

        public override string Hints => "Enter read · r reply · n new post · m/M mark read/unread · s fetch · Esc back";

        public override Task ShownAsync(ITuiHost host) {
            return LoadAsync(host);
        }

        protected override string RowText(ThreadRow item, int width) {
            var node = item.Node;
            var indent = new string(' ', Math.Min(item.Depth, MaxIndent) * 2);
            var mark = node.IsRead ? "  " : "● ";
            var from = Canvas.Truncate(TextSanitizer.ForSingleLine(node.From), 22).PadRight(22);
            var date = node.Date.LocalDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var subject = TextSanitizer.ForSingleLine(node.Subject);
            var fixedWidth = 2 + 22 + 1 + 10 + 2 + indent.Length;
            return $" {mark}{from} {date}  {indent}{Canvas.Truncate(subject, Math.Max(8, width - fixedWidth))}";
        }

        protected override Style RowStyle(ThreadRow item, TuiPalette palette) {
            return item.Node.IsRead ? palette.Muted : palette.Unread;
        }

        public override async Task HandleKeyAsync(Key key, ITuiHost host) {
            if (Navigate(key)) {
                return;
            }

            if (key.Code == KeyCode.Escape || key.Is('q')) {
                host.Pop();
            } else if (key.Is('s')) {
                await SyncAsync(host);
            } else if (key.Is('n')) {
                await ComposeFlow.StartAsync(host, ct => host.Backend.NewPostAsync(_group.Id, ct));
            } else if (Current?.Node.ArticleId is { } id) {
                await ArticleActionAsync(key, id, host);
            }
        }

        private async Task ArticleActionAsync(Key key, Guid id, ITuiHost host) {
            if (key.Code == KeyCode.Enter) {
                host.Push(new MessageView(id));
            } else if (key.Is('r')) {
                await ComposeFlow.StartAsync(host, ct => host.Backend.ReplyAsync(id, ct));
            } else if (key.Is('m') || key.Is('M')) {
                var read = key.Is('m');
                if (await host.RunAsync("Updating…", ct => host.Backend.MarkReadAsync([id], read, ct))) {
                    await LoadAsync(host);
                }
            }
        }

        private async Task SyncAsync(ITuiHost host) {
            SyncResultDto? result = null;
            if (await host.RunAsync($"Fetching headers for {_group.Name}…", async ct => result = await host.Backend.SyncAsync(_group.Id, ct)) && result is not null) {
                await LoadAsync(host);
                host.ShowInfo($"{result.NewArticles} new messages.");
            }
        }

        private async Task LoadAsync(ITuiHost host) {
            var threads = await host.Backend.GetThreadsAsync(_group.Id, CancellationToken.None);
            var rows = new List<ThreadRow>();
            foreach (var thread in threads) {
                Flatten(thread, 0, rows);
            }

            Items = rows;
        }

        private static void Flatten(ThreadDto node, int depth, List<ThreadRow> rows) {
            rows.Add(new ThreadRow(node, depth));
            foreach (var child in node.Children) {
                Flatten(child, depth + 1, rows);
            }
        }
    }
}
