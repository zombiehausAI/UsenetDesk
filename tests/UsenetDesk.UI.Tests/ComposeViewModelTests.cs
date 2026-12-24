using UsenetDesk.Core.Api;
using UsenetDesk.TestSupport;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class ComposeViewModelTests {
        private static FakeDeskBackend BackendWithIdentity() {
            var backend = new FakeDeskBackend();
            backend.Identities.Add(new IdentityDto(Guid.NewGuid(), "Me", "Me", "me@example.com", string.Empty, true));
            return backend;
        }

        [Fact]
        public async Task AReplyOpensInTheEditingStepWithTheQuote() {
            using var model = new ComposeViewModel(BackendWithIdentity());

            await model.StartReplyAsync(Guid.NewGuid());

            Assert.Equal(ComposeStep.Editing, model.Step);
            Assert.StartsWith("Re:", model.Subject, StringComparison.Ordinal);
        }

        [Fact]
        public async Task WithoutAnIdentityTheFirstStepAsksForOneAndThenContinuesToTheEditor() {
            using var model = new ComposeViewModel(new FakeDeskBackend());
            await model.StartNewAsync(Guid.NewGuid());
            Assert.Equal(ComposeStep.NeedsIdentity, model.Step);

            Assert.False(await model.SaveIdentityAsync("Me", "not-an-email"));
            Assert.True(await model.SaveIdentityAsync("Me", "me@example.com"));

            Assert.Equal(ComposeStep.Editing, model.Step);
        }

        [Fact]
        public async Task NothingIsSentWithoutGoingThroughThePreview() {
            var backend = BackendWithIdentity();
            using var model = new ComposeViewModel(backend);
            await model.StartReplyAsync(Guid.NewGuid());

            await model.ShowPreviewAsync();
            Assert.Empty(backend.Sent);

            Assert.True(await model.SendAsync());
            Assert.Single(backend.Sent);
            Assert.Equal("Posted through Test server.", model.LastResult);
            Assert.Equal(ComposeStep.Closed, model.Step);
        }

        [Fact]
        public async Task ClosingAnEmptyDraftDeletesItAndAWrittenOneIsKept() {
            var backend = BackendWithIdentity();
            using var model = new ComposeViewModel(backend);
            await model.StartNewAsync(Guid.NewGuid());
            await model.CloseAsync();
            Assert.Single(backend.DeletedDrafts);

            await model.StartNewAsync(Guid.NewGuid());
            model.Subject = "Hello";
            await model.CloseAsync();
            Assert.Single(backend.DeletedDrafts);
            Assert.Contains(backend.SavedDrafts, d => d.Subject == "Hello");
        }
    }
}
