using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Downloads;
using UsenetDesk.Core.Secrets;
using UsenetDesk.Daemon.Hubs;
using UsenetDesk.Daemon.Secrets;
using UsenetDesk.Daemon.Servers;
using UsenetDesk.Data;
using UsenetDesk.Downloads.Engine;
using UsenetDesk.Downloads.Nzb;
using UsenetDesk.Downloads.Tools;

namespace UsenetDesk.Daemon.Downloads {
    /// <summary>Takes queued downloads one at a time (each one already uses every connection it may) and runs them to the end.</summary>
    public sealed partial class DownloadWorker : BackgroundService {
        public enum StopReason {
            Pause,
            Remove,
        }

        private const int MaxConcurrency = 30;
        private static readonly TimeSpan ToolTimeout = TimeSpan.FromHours(2);
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly DownloadFolders _folders;
        private readonly SecretVault _vault;
        private readonly ServerPoolRegistry _registry;
        private readonly IHubContext<EventsHub> _events;
        private readonly TimeProvider _time;
        private readonly ILogger<DownloadWorker> _log;
        private readonly SemaphoreSlim _wake = new(0);
        private readonly object _gate = new();
        private Guid? _currentId;
        private CancellationTokenSource? _currentCts;
        private StopReason? _currentReason;
        private Task _currentDone = Task.CompletedTask;

        public DownloadWorker(IDbContextFactory<UsenetDeskDbContext> factory, DownloadFolders folders, SecretVault vault, ServerPoolRegistry registry, IHubContext<EventsHub> events, TimeProvider time, ILogger<DownloadWorker> log) {
            _factory = factory;
            _folders = folders;
            _vault = vault;
            _registry = registry;
            _events = events;
            _time = time;
            _log = log;
        }

        public static string PasswordContext(Guid id) {
            return $"download:{id}:password";
        }

        public void Wake() {
            _wake.Release();
        }

        /// <summary>Asks the running download to stop. Returns false if that download is not the one running.</summary>
        public bool Stop(Guid id, StopReason reason) {
            lock (_gate) {
                if (_currentId != id || _currentCts is null) {
                    return false;
                }

                _currentReason = reason;
                _currentCts.Cancel();
                return true;
            }
        }

        public async Task StopAndWaitAsync(Guid id, CancellationToken cancellationToken) {
            if (Stop(id, StopReason.Remove)) {
                await _currentDone.WaitAsync(cancellationToken);
            }
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken) {
            await using (var db = await _factory.CreateDbContextAsync(stoppingToken)) {
                await db.DownloadJobs.Where(j => j.State == DownloadState.Downloading || j.State == DownloadState.Verifying || j.State == DownloadState.Unpacking || j.State == DownloadState.Finishing)
                    .ExecuteUpdateAsync(set => set.SetProperty(j => j.State, DownloadState.Queued), stoppingToken);
            }

            while (!stoppingToken.IsCancellationRequested) {
                try {
                    var next = await NextAsync(stoppingToken);
                    if (next is null) {
                        await _wake.WaitAsync(TimeSpan.FromSeconds(30), stoppingToken);
                        continue;
                    }

                    await RunJobAsync(next.Value, stoppingToken);
                } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) {
                    break;
                }
            }
        }

        private async Task<Guid?> NextAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            return await db.DownloadJobs.AsNoTracking().Where(j => j.State == DownloadState.Queued).OrderBy(j => j.Position).Select(j => (Guid?)j.Id).FirstOrDefaultAsync(cancellationToken);
        }

        private async Task RunJobAsync(Guid id, CancellationToken shutdown) {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(shutdown);
            var finished = new TaskCompletionSource();
            lock (_gate) {
                (_currentId, _currentCts, _currentReason, _currentDone) = (id, cts, null, finished.Task);
            }

            try {
                await ProcessAsync(id, cts.Token);
            } catch (OperationCanceledException) {
                StopReason? reason;
                lock (_gate) {
                    reason = _currentReason;
                }

                if (reason == StopReason.Pause) {
                    await UpdateAsync(id, set => set.SetProperty(j => j.State, DownloadState.Paused).SetProperty(j => j.Message, "Paused. It continues where it stopped."));
                } else if (reason is null) {
                    await UpdateAsync(id, set => set.SetProperty(j => j.State, DownloadState.Queued));
                    throw;
                }
            } catch (SecretException ex) {
                await FailAsync(id, ex.Message);
            } catch (Exception ex) when (ex is NzbException or IOException or UnauthorizedAccessException) {
                LogJobProblem(ex, id);
                await FailAsync(id, ex is NzbException ? ex.Message : "A file could not be read or written. Check free space and folder permissions.");
            } finally {
                lock (_gate) {
                    (_currentId, _currentCts) = (null, null);
                }

                finished.SetResult();
                await _events.Clients.All.SendAsync(EventNames.DownloadsChanged, CancellationToken.None);
            }
        }

        private async Task ProcessAsync(Guid id, CancellationToken cancellationToken) {
            DownloadJob job;
            await using (var db = await _factory.CreateDbContextAsync(cancellationToken)) {
                job = await db.DownloadJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, cancellationToken) ?? throw new OperationCanceledException();
            }

            await UpdateAsync(id, set => set.SetProperty(j => j.State, DownloadState.Downloading).SetProperty(j => j.Message, string.Empty));
            var nzb = NzbParser.Parse(await File.ReadAllBytesAsync(_folders.NzbFile(id), cancellationToken));
            var password = string.IsNullOrEmpty(job.ProtectedPassword) ? null : _vault.Store.Unprotect(job.ProtectedPassword, PasswordContext(id));
            var complete = await _folders.NewResultDirectoryAsync(job.Name, cancellationToken);
            var plan = new DownloadPlan(nzb, _folders.WorkDirectory(id), complete, password, job.Unpack, DeleteArchivesAfterUnpack: true);
            var downloader = new ReleaseDownloader(await _registry.GetFetcherAsync(cancellationToken), await ConcurrencyAsync(cancellationToken),
                new ReleaseFinisher(new Par2Runner(ToolLocator.Par2(), ToolTimeout), new ArchiveExtractor(ToolLocator.SevenZip(), ToolTimeout)));

            DownloadProgress? latest = null;
            var run = downloader.RunAsync(plan, new Progress<DownloadProgress>(p => Volatile.Write(ref latest, p)), cancellationToken);
            while (!run.IsCompleted) {
                await Task.WhenAny(run, Task.Delay(500, CancellationToken.None));
                if (Volatile.Read(ref latest) is { } progress) {
                    await SaveProgressAsync(id, progress);
                }
            }

            var summary = await run;
            if (summary.Success) {
                await UpdateAsync(id, set => set.SetProperty(j => j.State, DownloadState.Completed).SetProperty(j => j.DoneBytes, j => j.TotalBytes).SetProperty(j => j.Message, summary.Message)
                    .SetProperty(j => j.FailedSegments, summary.FailedSegments).SetProperty(j => j.CompletedAt, _time.GetUtcNow()).SetProperty(j => j.ResultPath, complete));
                Directory.Delete(_folders.JobDirectory(id), recursive: true);
            } else {
                await FailAsync(id, summary.Message, summary.FailedSegments);
            }
        }

        private async Task<int> ConcurrencyAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var total = await db.Servers.Where(s => s.Enabled).SumAsync(s => s.MaxConnections - s.ReservedReadConnections, cancellationToken);
            return Math.Clamp(total, 1, MaxConcurrency);
        }

        private Task SaveProgressAsync(Guid id, DownloadProgress progress) {
            var state = progress.Stage switch {
                DownloadStage.Verifying => DownloadState.Verifying,
                DownloadStage.Unpacking => DownloadState.Unpacking,
                DownloadStage.Finishing => DownloadState.Finishing,
                _ => DownloadState.Downloading,
            };
            return UpdateAsync(id, set => set.SetProperty(j => j.State, state).SetProperty(j => j.DoneBytes, progress.BytesDone).SetProperty(j => j.FailedSegments, progress.FailedSegments).SetProperty(j => j.Message, progress.Message));
        }

        private Task FailAsync(Guid id, string message, int failedSegments = 0) {
            return UpdateAsync(id, set => set.SetProperty(j => j.State, DownloadState.Failed).SetProperty(j => j.Message, message).SetProperty(j => j.FailedSegments, failedSegments).SetProperty(j => j.CompletedAt, _time.GetUtcNow()));
        }

        /// <summary>Updates by id without tracking, so a download removed meanwhile is simply not found instead of causing an error.</summary>
        private async Task UpdateAsync(Guid id, Action<Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder<DownloadJob>> change) {
            await using var db = await _factory.CreateDbContextAsync(CancellationToken.None);
            await db.DownloadJobs.Where(j => j.Id == id).ExecuteUpdateAsync(change, CancellationToken.None);
            await _events.Clients.All.SendAsync(EventNames.DownloadsChanged, CancellationToken.None);
        }

        [LoggerMessage(Level = LogLevel.Warning, Message = "Download {Id} stopped with a file problem")]
        private partial void LogJobProblem(Exception ex, Guid id);
    }
}
