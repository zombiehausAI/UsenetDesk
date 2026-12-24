using UsenetDesk.Core.Api;
using UsenetDesk.Core.Downloads;
using UsenetDesk.TestSupport;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class QueueViewModelTests {
        private static DownloadDto Job(string name, DownloadState state, long done = 0, long total = 1000) {
            return new DownloadDto(Guid.NewGuid(), name, state, total, done, 0, string.Empty, true, DateTimeOffset.UtcNow, state is DownloadState.Completed or DownloadState.Failed ? DateTimeOffset.UtcNow : null, string.Empty);
        }

        [Fact]
        public async Task JobsAreSplitIntoInProgressAndFinished() {
            var backend = new FakeDeskBackend();
            backend.Downloads.AddRange([Job("a", DownloadState.Downloading), Job("b", DownloadState.Queued), Job("c", DownloadState.Completed), Job("d", DownloadState.Failed)]);
            var model = new QueueViewModel(backend);

            await model.LoadAsync();

            Assert.Equal(LoadState.Ready, model.State);
            Assert.Equal(["a", "b"], model.Active.Select(j => j.Name));
            Assert.Equal(2, model.Finished.Count);
            Assert.Equal(1, model.Running);
            Assert.Equal(1, model.Waiting);
        }

        [Fact]
        public async Task AnEmptyQueueIsEmpty() {
            var model = new QueueViewModel(new FakeDeskBackend());

            await model.LoadAsync();

            Assert.True(model.IsEmpty);
        }

        [Fact]
        public async Task PauseResumeAndRemoveReachTheDaemon() {
            var backend = new FakeDeskBackend();
            var job = Job("a", DownloadState.Downloading);
            backend.Downloads.Add(job);
            var model = new QueueViewModel(backend);
            await model.LoadAsync();

            await model.PauseAsync(job.Id);
            await model.ResumeAsync(job.Id);
            await model.RemoveAsync(job.Id);

            Assert.Equal(["pause", "resume", "remove"], backend.DownloadActions.Select(a => a.Action));
            Assert.True(model.IsEmpty);
        }

        [Fact]
        public async Task AnNzbFileIsReadAndQueued() {
            var backend = new FakeDeskBackend();
            var model = new QueueViewModel(backend);
            var path = Path.Combine(Path.GetTempPath(), $"ud-{Guid.NewGuid():N}.nzb");
            await File.WriteAllTextAsync(path, "<nzb/>");
            try {
                await model.AddNzbFileAsync(path);
            } finally {
                File.Delete(path);
            }

            Assert.Single(backend.AddedNzbs);
            Assert.True(model.NoticeIsGood);
        }

        [Fact]
        public async Task AMissingFileIsExplainedAndNothingIsSent() {
            var backend = new FakeDeskBackend();
            var model = new QueueViewModel(backend);

            await model.AddNzbFileAsync("/nonexistent/file.nzb");

            Assert.Empty(backend.AddedNzbs);
            Assert.False(model.NoticeIsGood);
            Assert.Contains("could not be found", model.Notice, StringComparison.Ordinal);
        }
    }
}
