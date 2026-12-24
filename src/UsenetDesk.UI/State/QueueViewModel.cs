using UsenetDesk.Client;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Downloads;

namespace UsenetDesk.UI.State {
    /// <summary>The download queue: the list, its actions, and a gentle refresh while the screen is open.</summary>
    public sealed class QueueViewModel : ViewModelBase, IDisposable {
        public const long MaxNzbBytes = 50L * 1024 * 1024;
        private static readonly TimeSpan PollEvery = TimeSpan.FromSeconds(2);
        private readonly IDeskBackend _backend;
        private CancellationTokenSource? _polling;

        public QueueViewModel(IDeskBackend backend) {
            _backend = backend;
        }

        public LoadState State { get; private set; } = LoadState.Loading;

        public string Message { get; private set; } = string.Empty;

        public string Notice { get; private set; } = string.Empty;

        public bool NoticeIsOffline { get; private set; }

        public bool NoticeIsGood { get; private set; }

        public IReadOnlyList<DownloadDto> Active { get; private set; } = [];

        public IReadOnlyList<DownloadDto> Finished { get; private set; } = [];

        public int Running => Active.Count(j => j.State is not (DownloadState.Queued or DownloadState.Paused));

        public int Waiting => Active.Count(j => j.State is DownloadState.Queued);

        public bool IsEmpty => Active.Count == 0 && Finished.Count == 0;

        public async Task LoadAsync() {
            if (State != LoadState.Ready) {
                State = LoadState.Loading;
                Notify();
            }

            await RefreshAsync();
        }

        /// <summary>Reloads the list. A failure on the first load replaces the screen; later it is only a banner, so the list stays readable.</summary>
        public async Task RefreshAsync() {
            try {
                Apply(await _backend.ListDownloadsAsync(CancellationToken.None));
                if (State != LoadState.Ready) {
                    State = LoadState.Ready;
                }

                if (NoticeIsOffline) {
                    Dismiss();
                }
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                if (State == LoadState.Ready) {
                    (Notice, NoticeIsOffline, NoticeIsGood) = (failure.Message, failure.IsOffline, false);
                } else {
                    State = failure.IsOffline ? LoadState.Offline : LoadState.Error;
                    Message = failure.Message;
                }
            }

            Notify();
        }

        public Task PauseAsync(Guid id) {
            return ActAsync(() => _backend.PauseDownloadAsync(id, CancellationToken.None));
        }

        /// <summary>Resuming also retries a failed download, picking up the pieces already on disk.</summary>
        public Task ResumeAsync(Guid id) {
            return ActAsync(() => _backend.ResumeDownloadAsync(id, CancellationToken.None));
        }

        public Task RemoveAsync(Guid id) {
            return ActAsync(() => _backend.RemoveDownloadAsync(id, false, CancellationToken.None));
        }

        public async Task AddNzbFileAsync(string path) {
            byte[] bytes;
            try {
                var info = new FileInfo(path);
                if (!info.Exists) {
                    Say("That file could not be found.", false);
                    return;
                }

                if (info.Length > MaxNzbBytes) {
                    Say("That file is too large to be an NZB file.", false);
                    return;
                }

                bytes = await File.ReadAllBytesAsync(path);
            } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) {
                Say("That file could not be read.", false);
                return;
            }

            await ActAsync(async () => {
                var job = await _backend.AddNzbAsync(new AddDownloadRequest(bytes, null, null), CancellationToken.None);
                Say($"Added “{job.Name}” to the queue.", true);
            });
        }

        public void Dismiss() {
            (Notice, NoticeIsOffline, NoticeIsGood) = (string.Empty, false, false);
            Notify();
        }

        public void StartPolling() {
            if (_polling is not null) {
                return;
            }

            _polling = new CancellationTokenSource();
            _ = PollAsync(_polling.Token);
        }

        public void StopPolling() {
            _polling?.Cancel();
            _polling?.Dispose();
            _polling = null;
        }

        public void Dispose() {
            StopPolling();
        }

        private async Task PollAsync(CancellationToken token) {
            using var timer = new PeriodicTimer(PollEvery);
            try {
                while (await timer.WaitForNextTickAsync(token)) {
                    if (State == LoadState.Ready) {
                        await RefreshAsync();
                    }
                }
            } catch (OperationCanceledException) {
                // The screen was closed.
            }
        }

        private async Task ActAsync(Func<Task> action) {
            try {
                await action();
                await RefreshAsync();
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                Say(failure.Message, false, failure.IsOffline);
            }
        }

        private void Say(string text, bool good, bool offline = false) {
            (Notice, NoticeIsOffline, NoticeIsGood) = (text, offline, good);
            Notify();
        }

        private void Apply(IReadOnlyList<DownloadDto> jobs) {
            Active = jobs.Where(j => !DownloadText.IsFinished(j)).OrderBy(j => j.CreatedAt).ToList();
            Finished = jobs.Where(DownloadText.IsFinished).OrderByDescending(j => j.CompletedAt ?? j.CreatedAt).ToList();
        }
    }
}
