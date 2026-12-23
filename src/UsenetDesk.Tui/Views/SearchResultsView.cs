using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Text;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    public sealed class SearchResultsView : ListView<ArticleSummary> {
        private readonly string _query;

        public SearchResultsView(string query) {
            _query = query;
            EmptyMessage = "Nothing matched.";
        }

        public override string Title => $"Search: {_query}";

        public override string Hints => "Enter read · Esc back";

        public override async Task ShownAsync(ITuiHost host) {
            Items = await host.Backend.SearchAsync(_query, CancellationToken.None);
        }

        protected override string RowText(ArticleSummary item, int width) {
            var from = Canvas.Truncate(TextSanitizer.ForSingleLine(item.From), 22).PadRight(22);
            return $"  {from} {item.Date.LocalDateTime:yyyy-MM-dd}  {TextSanitizer.ForSingleLine(item.Subject)}";
        }

        public override Task HandleKeyAsync(Key key, ITuiHost host) {
            if (Navigate(key)) {
                return Task.CompletedTask;
            }

            if (key.Code == KeyCode.Escape || key.Is('q')) {
                host.Pop();
            } else if (key.Code == KeyCode.Enter && Current is { } hit) {
                host.Push(new MessageView(hit.Id));
            }

            return Task.CompletedTask;
        }
    }
}
