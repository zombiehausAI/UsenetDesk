using UsenetDesk.Core.Api;
using UsenetDesk.Core.Groups;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Compose;
using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.Views {
    public sealed class GroupListView : ListView<GroupDto> {
        private bool _offeredSetup;

        public GroupListView() {
            EmptyMessage = "No groups yet. Press a to subscribe to one.";
        }

        public override string Title => "Groups";

        public override string Hints => "Enter open · a subscribe · u unsubscribe · s sync · / search · n new post · ? help · q quit";

        protected override string RowText(GroupDto item, int width) {
            var unread = item.Unread > 0 ? $"{item.Unread,6} unread" : string.Empty;
            var name = Canvas.Truncate(item.Name, Math.Max(10, width - 20));
            return $" {name.PadRight(Math.Max(10, width - 20))} {unread}";
        }

        protected override Style RowStyle(GroupDto item, TuiPalette palette) {
            return item.Unread > 0 ? palette.Unread : palette.Muted;
        }

        public override async Task ShownAsync(ITuiHost host) {
            Items = await host.Backend.ListGroupsAsync(CancellationToken.None);
            if (!_offeredSetup && (await host.Backend.ListServersAsync(CancellationToken.None)).Count == 0) {
                _offeredSetup = true;
                host.Push(SetupForms.Server());
            }
        }

        public override async Task HandleKeyAsync(Key key, ITuiHost host) {
            if (Navigate(key)) {
                return;
            }

            var group = Current;
            if (key.Code == KeyCode.Enter && group is not null) {
                host.Push(new ThreadListView(group));
            } else if (key.Is('q')) {
                host.Quit();
            } else if (key.Is('?')) {
                host.Push(HelpText.View());
            } else if (key.Is('a')) {
                host.Push(new PromptView("Subscribe", "Group name (for example comp.lang.c):", SubscribeAsync));
            } else if (key.Is('/')) {
                host.Push(new PromptView("Search", "Search all stored headers:", (query, h) => {
                    h.Push(new SearchResultsView(query));
                    return Task.CompletedTask;
                }));
            } else if (group is not null) {
                await GroupActionAsync(key, group, host);
            }
        }

        private async Task GroupActionAsync(Key key, GroupDto group, ITuiHost host) {
            if (key.Is('s')) {
                await SyncAsync(group, host);
            } else if (key.Is('u')) {
                host.Push(new ConfirmView("Unsubscribe", [$"Unsubscribe from {group.Name}?", "Stored headers for it are kept until retention removes them."], async h => {
                    await h.RunAsync("Unsubscribing…", ct => h.Backend.UnsubscribeAsync(group.Id, ct));
                    await ShownAsync(h);
                }));
            } else if (key.Is('n')) {
                await ComposeFlow.StartAsync(host, ct => host.Backend.NewPostAsync(group.Id, ct));
            }
        }

        private async Task SubscribeAsync(string name, ITuiHost host) {
            if (name.Length == 0) {
                return;
            }

            if (await host.RunAsync("Subscribing…", ct => host.Backend.SubscribeAsync(name, GroupSection.Discussions, ct))) {
                host.ShowInfo($"Subscribed to {name}. Press s to fetch its messages.");
                await ShownAsync(host);
            }
        }

        private async Task SyncAsync(GroupDto group, ITuiHost host) {
            SyncResultDto? result = null;
            if (await host.RunAsync($"Fetching headers for {group.Name}…", async ct => result = await host.Backend.SyncAsync(group.Id, ct)) && result is not null) {
                var problem = result.Problems.Count > 0 ? " " + result.Problems[0] : string.Empty;
                host.ShowInfo($"{result.NewArticles} new, {result.SkippedOld} older than your retention skipped.{problem}");
                await ShownAsync(host);
            }
        }
    }
}
