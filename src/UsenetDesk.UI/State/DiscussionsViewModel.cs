using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Groups;

namespace UsenetDesk.UI.State {
    /// <summary>Everything the Discussions screen shows and does. It holds no UI, so it can be tested without a window.</summary>
    public sealed class DiscussionsViewModel : ViewModelBase {
        private readonly IDeskBackend _backend;

        public DiscussionsViewModel(IDeskBackend backend) {
            _backend = backend;
        }

        public LoadState State { get; private set; } = LoadState.Loading;

        public string Message { get; private set; } = string.Empty;

        /// <summary>A problem from the last action that does not replace the whole screen.</summary>
        public string Notice { get; private set; } = string.Empty;

        public bool NoticeIsOffline { get; private set; }

        /// <summary>True when the notice reports something that went well, such as a post that was sent.</summary>
        public bool NoticeIsGood { get; private set; }

        public int ServerCount { get; private set; }

        public IReadOnlyList<GroupDto> Groups { get; private set; } = [];

        public GroupDto? SelectedGroup { get; private set; }

        public IReadOnlyList<ThreadRow> Rows { get; private set; } = [];

        public bool LoadingThreads { get; private set; }

        public Guid? SelectedArticleId { get; private set; }

        public ArticleContentDto? Article { get; private set; }

        public bool Busy { get; private set; }

        /// <summary>Images start hidden in binary groups, where they can be large or unwelcome.</summary>
        public bool HideImagesByDefault => SelectedGroup?.Section == GroupSection.Binaries;

        public async Task InitializeAsync() {
            State = LoadState.Loading;
            Notify();
            await GuardAsync(async () => {
                ServerCount = (await _backend.ListServersAsync(CancellationToken.None)).Count;
                if (ServerCount == 0) {
                    State = LoadState.NoServer;
                    return;
                }

                await LoadGroupsAsync();
                State = LoadState.Ready;
            }, fatal: true);
        }

        public async Task SelectGroupAsync(Guid id) {
            var group = Groups.FirstOrDefault(g => g.Id == id);
            if (group is null) {
                return;
            }

            SelectedGroup = group;
            SelectedArticleId = null;
            Article = null;
            Rows = [];
            LoadingThreads = true;
            Notify();
            await GuardAsync(() => LoadThreadsAsync(group.Id));
            LoadingThreads = false;
            Notify();
        }

        public async Task SelectArticleAsync(Guid articleId) {
            SelectedArticleId = articleId;
            Article = null;
            Notify();
            await GuardAsync(async () => {
                Article = await _backend.GetArticleAsync(articleId, CancellationToken.None);
                await _backend.MarkReadAsync([articleId], true, CancellationToken.None);
                await RefreshAfterReadAsync();
            });
        }

        public Task FetchAsync() {
            return GuardAsync(async () => {
                if (SelectedGroup is not { } group) {
                    return;
                }

                Busy = true;
                Notify();
                try {
                    var result = await _backend.SyncAsync(group.Id, CancellationToken.None);
                    await LoadGroupsAsync();
                    await LoadThreadsAsync(group.Id);
                    Notice = result.Problems.Count > 0 ? result.Problems[0] : string.Empty;
                    NoticeIsOffline = false;
                    NoticeIsGood = false;
                } finally {
                    Busy = false;
                }
            });
        }

        public Task SubscribeAsync(string name) {
            return GuardAsync(async () => {
                var group = await _backend.SubscribeAsync(name.Trim(), GroupSection.Discussions, CancellationToken.None);
                await LoadGroupsAsync();
                await SelectGroupAsync(group.Id);
            });
        }

        /// <summary>The user chose to set up a server later. The screen works without one, and offers setup again.</summary>
        public void SkipSetup() {
            State = LoadState.Ready;
            Notify();
        }

        public void ShowSetup() {
            State = LoadState.NoServer;
            Notify();
        }

        public void ShowResult(string message) {
            (Notice, NoticeIsOffline, NoticeIsGood) = (message, false, true);
            Notify();
        }

        public void DismissNotice() {
            Notice = string.Empty;
            NoticeIsGood = false;
            Notify();
        }

        /// <summary>Runs an action; a known failure becomes a message instead of a crash. Fatal ones replace the whole screen.</summary>
        private async Task GuardAsync(Func<Task> action, bool fatal = false) {
            try {
                await action();
                if (fatal) {
                    Message = string.Empty;
                }
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                if (fatal) {
                    State = failure.IsOffline ? LoadState.Offline : LoadState.Error;
                    Message = failure.Message;
                } else {
                    Notice = failure.Message;
                    NoticeIsOffline = failure.IsOffline;
                    NoticeIsGood = false;
                }
            }

            Notify();
        }

        private async Task LoadGroupsAsync() {
            Groups = await _backend.ListGroupsAsync(CancellationToken.None);
            if (SelectedGroup is { } current) {
                SelectedGroup = Groups.FirstOrDefault(g => g.Id == current.Id);
            }
        }

        private async Task LoadThreadsAsync(Guid groupId) {
            var threads = await _backend.GetThreadsAsync(groupId, CancellationToken.None);
            var rows = new List<ThreadRow>();
            foreach (var thread in threads) {
                Flatten(thread, 0, rows);
            }

            Rows = rows;
        }

        private async Task RefreshAfterReadAsync() {
            await LoadGroupsAsync();
            if (SelectedGroup is { } group) {
                await LoadThreadsAsync(group.Id);
            }
        }

        private static void Flatten(ThreadDto node, int depth, List<ThreadRow> rows) {
            rows.Add(new ThreadRow(node, depth));
            foreach (var child in node.Children) {
                Flatten(child, depth + 1, rows);
            }
        }
    }
}
