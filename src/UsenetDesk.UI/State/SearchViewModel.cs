using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Articles;
using UsenetDesk.Core.Indexers;

namespace UsenetDesk.UI.State {
    /// <summary>Searching releases on the indexers, or messages in the headers already downloaded.</summary>
    public sealed class SearchViewModel : ViewModelBase {
        private readonly IDeskBackend _backend;
        private int _generation;

        public SearchViewModel(IDeskBackend backend) {
            _backend = backend;
        }

        public SearchScope Scope { get; private set; }

        public string Text { get; set; } = string.Empty;

        public ReleaseCategory Category { get; private set; }

        public SearchPhase Phase { get; private set; } = SearchPhase.Start;

        public int IndexerCount { get; private set; }

        public IReadOnlyList<SearchResult> Releases { get; private set; } = [];

        public IReadOnlyList<ArticleSummary> Messages { get; private set; } = [];

        /// <summary>One line per indexer that did not answer.</summary>
        public IReadOnlyList<string> Problems { get; private set; } = [];

        public SearchResult? SelectedRelease { get; private set; }

        public ArticleSummary? SelectedMessage { get; private set; }

        public string Notice { get; private set; } = string.Empty;

        public bool NoticeIsGood { get; private set; }

        public bool NoticeIsOffline { get; private set; }

        public bool Busy { get; private set; }

        public async Task InitializeAsync() {
            await GuardAsync(async () => {
                IndexerCount = (await _backend.ListIndexersAsync(CancellationToken.None)).Count(i => i.Enabled);
                if (Scope == SearchScope.Releases && IndexerCount == 0) {
                    Phase = SearchPhase.NoIndexers;
                } else if (Phase == SearchPhase.NoIndexers) {
                    Phase = SearchPhase.Start;
                }
            });
        }

        public void SetScope(SearchScope scope) {
            if (Scope == scope) {
                return;
            }

            _generation++;
            Scope = scope;
            Phase = scope == SearchScope.Releases && IndexerCount == 0 ? SearchPhase.NoIndexers : SearchPhase.Start;
            (Releases, Messages, Problems, SelectedRelease, SelectedMessage) = ([], [], [], null, null);
            Notify();
        }

        public async Task SetCategoryAsync(ReleaseCategory category) {
            Category = category;
            Notify();
            if (Phase is SearchPhase.Results or SearchPhase.None) {
                await SearchAsync();
            }
        }

        public async Task SearchAsync() {
            var text = Text.Trim();
            if (text.Length == 0 || (Scope == SearchScope.Releases && IndexerCount == 0)) {
                return;
            }

            var generation = ++_generation;
            Phase = SearchPhase.Loading;
            (SelectedRelease, SelectedMessage, Problems) = (null, null, []);
            Dismiss();
            await GuardAsync(async () => {
                if (Scope == SearchScope.Releases) {
                    var response = await _backend.SearchReleasesAsync(new SearchQuery(text, Categories: ReleaseCategories.Ids(Category)), CancellationToken.None);
                    if (generation != _generation) {
                        return;
                    }

                    Releases = response.Results;
                    Problems = response.Failures.Select(f => $"{f.Key}: {f.Value}").ToList();
                    Phase = Releases.Count > 0 ? SearchPhase.Results : response.Failures.Count >= IndexerCount && IndexerCount > 0 ? SearchPhase.Failed : SearchPhase.None;
                    SelectedRelease = Releases.Count > 0 ? Releases[0] : null;
                } else {
                    var found = await _backend.SearchAsync(text, CancellationToken.None);
                    if (generation != _generation) {
                        return;
                    }

                    Messages = found;
                    Phase = found.Count > 0 ? SearchPhase.Results : SearchPhase.None;
                    SelectedMessage = found.Count > 0 ? found[0] : null;
                }
            }, onFailure: () => {
                if (generation == _generation) {
                    Phase = SearchPhase.Start;
                }
            });
        }

        public void Select(SearchResult release) {
            SelectedRelease = release;
            Notify();
        }

        public void Select(ArticleSummary message) {
            SelectedMessage = message;
            Notify();
        }

        public async Task DownloadSelectedAsync() {
            if (SelectedRelease is not { } release) {
                return;
            }

            Busy = true;
            Notify();
            await GuardAsync(async () => {
                await _backend.AddReleaseAsync(new AddIndexerDownloadRequest(release.IndexerId, release.ResultId, release.Title), CancellationToken.None);
                (Notice, NoticeIsGood, NoticeIsOffline) = ($"Added “{release.Title}” to the queue.", true, false);
            });
            Busy = false;
            Notify();
        }

        public void Dismiss() {
            (Notice, NoticeIsGood, NoticeIsOffline) = (string.Empty, false, false);
        }

        public void DismissAndRedraw() {
            Dismiss();
            Notify();
        }

        private async Task GuardAsync(Func<Task> action, Action? onFailure = null) {
            try {
                await action();
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                (Notice, NoticeIsGood, NoticeIsOffline) = (failure.Message, false, failure.IsOffline);
                onFailure?.Invoke();
            }

            Notify();
        }
    }
}
