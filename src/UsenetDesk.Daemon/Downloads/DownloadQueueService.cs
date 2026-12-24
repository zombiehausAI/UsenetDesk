using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Downloads;
using UsenetDesk.Daemon.Hubs;
using UsenetDesk.Daemon.Indexers;
using UsenetDesk.Daemon.Secrets;
using UsenetDesk.Data;
using UsenetDesk.Downloads.Files;
using UsenetDesk.Downloads.Nzb;

namespace UsenetDesk.Daemon.Downloads {
    /// <summary>The queue the user sees: add, pause, resume, retry and remove. The worker does the actual downloading.</summary>
    public sealed class DownloadQueueService {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly DownloadFolders _folders;
        private readonly SecretVault _vault;
        private readonly DownloadWorker _worker;
        private readonly ReleaseSearchService _search;
        private readonly IHubContext<EventsHub> _events;
        private readonly TimeProvider _time;

        public DownloadQueueService(IDbContextFactory<UsenetDeskDbContext> factory, DownloadFolders folders, SecretVault vault, DownloadWorker worker, ReleaseSearchService search, IHubContext<EventsHub> events, TimeProvider time) {
            _factory = factory;
            _folders = folders;
            _vault = vault;
            _worker = worker;
            _search = search;
            _events = events;
            _time = time;
        }

        public async Task<IReadOnlyList<DownloadDto>> ListAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var jobs = await db.DownloadJobs.AsNoTracking().ToListAsync(cancellationToken);
            return jobs.OrderBy(job => job.State is DownloadState.Completed or DownloadState.Failed ? 1 : 0).ThenBy(job => job.Position).Select(DownloadMapper.ToDto).ToList();
        }

        public async Task<DownloadDto> AddAsync(AddDownloadRequest request, CancellationToken cancellationToken) {
            var nzb = NzbParser.Parse(request.Nzb);
            var name = !string.IsNullOrWhiteSpace(request.Name) ? request.Name : nzb.Meta.GetValueOrDefault("title") ?? "download";
            var password = !string.IsNullOrEmpty(request.Password) ? request.Password : nzb.Meta.GetValueOrDefault("password");
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var job = new DownloadJob {
                Name = SafeFileName.Clean(name),
                TotalBytes = nzb.TotalBytes,
                Unpack = request.Unpack,
                CreatedAt = _time.GetUtcNow(),
                Position = (await db.DownloadJobs.MaxAsync(j => (long?)j.Position, cancellationToken) ?? 0) + 1,
            };
            if (!string.IsNullOrEmpty(password)) {
                job.ProtectedPassword = _vault.Store.Protect(password, DownloadWorker.PasswordContext(job.Id));
            }

            Directory.CreateDirectory(_folders.JobDirectory(job.Id), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            await File.WriteAllBytesAsync(_folders.NzbFile(job.Id), request.Nzb, cancellationToken);
            File.SetUnixFileMode(_folders.NzbFile(job.Id), UnixFileMode.UserRead | UnixFileMode.UserWrite);
            db.DownloadJobs.Add(job);
            await db.SaveChangesAsync(cancellationToken);
            await Changed();
            _worker.Wake();
            return DownloadMapper.ToDto(job);
        }

        public async Task<DownloadDto> AddFromIndexerAsync(AddIndexerDownloadRequest request, CancellationToken cancellationToken) {
            var nzb = await _search.GetNzbAsync(request.IndexerId, request.ResultId, cancellationToken);
            return await AddAsync(new AddDownloadRequest(nzb, request.Name, null, request.Unpack), cancellationToken);
        }

        public async Task PauseAsync(Guid id, CancellationToken cancellationToken) {
            if (!_worker.Stop(id, DownloadWorker.StopReason.Pause)) {
                await SetStateAsync(id, DownloadState.Paused, [DownloadState.Queued], cancellationToken);
            }
        }

        public async Task ResumeAsync(Guid id, CancellationToken cancellationToken) {
            await SetStateAsync(id, DownloadState.Queued, [DownloadState.Paused, DownloadState.Failed], cancellationToken);
            _worker.Wake();
        }

        public async Task RemoveAsync(Guid id, bool deleteFiles, CancellationToken cancellationToken) {
            await _worker.StopAndWaitAsync(id, cancellationToken);
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var job = await db.DownloadJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That download is no longer in the list.");
            if (deleteFiles && job.ResultPath.Length > 0 && Directory.Exists(job.ResultPath)
                && _folders.IsInsideDownloads(job.ResultPath, await _folders.DownloadsRootAsync(cancellationToken))) {
                Directory.Delete(job.ResultPath, recursive: true);
            }

            if (Directory.Exists(_folders.JobDirectory(id))) {
                Directory.Delete(_folders.JobDirectory(id), recursive: true);
            }

            db.DownloadJobs.Remove(job);
            await db.SaveChangesAsync(cancellationToken);
            await Changed();
        }

        private async Task SetStateAsync(Guid id, DownloadState state, DownloadState[] allowedFrom, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var job = await db.DownloadJobs.FirstOrDefaultAsync(j => j.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That download is no longer in the list.");
            if (!allowedFrom.Contains(job.State)) {
                throw new InvalidOperationException($"This download is {job.State.ToString().ToLowerInvariant()}, so that cannot be done now.");
            }

            job.State = state;
            if (state == DownloadState.Queued) {
                job.Message = string.Empty;
            }

            await db.SaveChangesAsync(cancellationToken);
            await Changed();
        }

        private Task Changed() {
            return _events.Clients.All.SendAsync(EventNames.DownloadsChanged);
        }
    }
}
