using UsenetDesk.Core.Api;
using UsenetDesk.Core.Groups;

namespace UsenetDesk.Tui.Tests {
    public class ReadingFlowTests {
        private static readonly Guid ArticleId = Guid.NewGuid();

        private static TestRig Rig() {
            var rig = new TestRig();
            rig.Backend.Servers.Add(new ServerDto(Guid.NewGuid(), "s", "h", 563, true, "u", true, 0, 5, 0, false, true, default, default, string.Empty, true));
            rig.Backend.Groups.Add(new GroupDto(Guid.NewGuid(), "comp.test", string.Empty, true, GroupSection.Discussions, 2, null, PostingStatus.Allowed));
            var reply = new ThreadDto(Guid.NewGuid(), "Re: Hello world", "bob@example.invalid", DateTimeOffset.UtcNow, false, 1, []);
            rig.Backend.Threads.Add(new ThreadDto(ArticleId, "Hello world", "alice@example.invalid", DateTimeOffset.UtcNow, false, 2, [reply]));
            rig.Backend.Article = new ArticleContentDto(ArticleId, "<a@b>", "Hello world", "alice@example.invalid", DateTimeOffset.UtcNow, "comp.test", string.Empty,
                "Plain body line\n> quoted line\n\u001b]0;pwned\u0007after escape", [new AttachmentDto(0, "cat.png", "image/png", 2048, true), new AttachmentDto(1, "tool.exe", "application/octet-stream", 10, false)], string.Empty);
            return rig;
        }

        [Fact]
        public async Task GroupListShowsGroupsWithUnreadCounts() {
            using var rig = Rig();
            var terminal = await rig.RunAsync(string.Empty);
            Assert.Contains("comp.test", terminal.Screen, StringComparison.Ordinal);
            Assert.Contains("2 unread", terminal.Screen, StringComparison.Ordinal);
            Assert.Contains("a subscribe", terminal.Screen, StringComparison.Ordinal);
        }

        [Fact]
        public async Task OpeningAThreadShowsIndentedReplies() {
            using var rig = Rig();
            var terminal = await rig.RunAsync("<enter>");
            Assert.Contains("Hello world", terminal.Screen, StringComparison.Ordinal);
            Assert.Contains("  Re: Hello world", terminal.Screen, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ReadingAMessageMarksItReadAndStripsTerminalEscapes() {
            using var rig = Rig();
            var terminal = await rig.RunAsync("<enter><enter>");
            Assert.Contains("Plain body line", terminal.Screen, StringComparison.Ordinal);
            Assert.Contains("> quoted line", terminal.Screen, StringComparison.Ordinal);
            Assert.DoesNotContain('\u001b', terminal.Everything);
            Assert.DoesNotContain('\u0007', terminal.Everything);
            Assert.Contains((ArticleId, true), rig.Backend.MarkedRead);
        }

        [Fact]
        public async Task OnlyImageAttachmentsOpenAndTheyAreSavedPrivately() {
            using var rig = Rig();
            rig.Backend.Attachment = new AttachmentData("../../cat.png", "image/png", [1, 2, 3]);
            await rig.RunAsync("<enter><enter>a<enter>");
            var opened = Assert.Single(rig.Tools.Opened);
            Assert.StartsWith(Path.Combine(rig.CacheDirectory, "attachments"), opened, StringComparison.Ordinal);
            Assert.EndsWith("cat.png", opened, StringComparison.Ordinal);
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(opened));

            var terminal = await rig.RunAsync("<enter><enter>a<down><enter>");
            Assert.Contains("Only images open from here", terminal.Screen, StringComparison.Ordinal);
            Assert.Single(rig.Tools.Opened);
        }

        [Fact]
        public async Task FirstRunOffersServerSetupAndSavesOnlyAfterASuccessfulTest() {
            using var rig = new TestRig();
            rig.Backend.TestOk = false;
            var terminal = await rig.RunAsync("<enter>news.example.com<enter><enter><enter>user<enter>secret<enter><enter>");
            Assert.Contains("Add a news server", terminal.Everything, StringComparison.Ordinal);
            Assert.Contains("The password was refused.", terminal.Screen, StringComparison.Ordinal);
            Assert.Null(rig.Backend.CreatedServer);

            using var good = new TestRig();
            await good.RunAsync("<enter>news.example.com<enter><enter><enter>user<enter>secret<enter><enter>");
            var saved = good.Backend.CreatedServer;
            Assert.NotNull(saved);
            Assert.Equal("news.example.com", saved.Host);
            Assert.Equal(563, saved.Port);
            Assert.True(saved.UseTls);
            Assert.Equal("secret", saved.Password);
        }

        [Fact]
        public async Task PasswordIsNeverDrawn() {
            using var rig = new TestRig();
            var terminal = await rig.RunAsync("<enter><enter><enter><enter>user<enter>hunter2");
            Assert.DoesNotContain("hunter2", terminal.Everything, StringComparison.Ordinal);
            Assert.Contains("•••••••", terminal.Screen, StringComparison.Ordinal);
        }

        [Fact]
        public async Task SubscribingAddsTheGroup() {
            using var rig = Rig();
            var terminal = await rig.RunAsync("anews.test<enter>");
            Assert.Contains("news.test", terminal.Screen, StringComparison.Ordinal);
            Assert.Equal(2, rig.Backend.Groups.Count);
        }

        [Fact]
        public async Task UnsubscribeNeedsAnExplicitYes() {
            using var rig = Rig();
            await rig.RunAsync("u<enter>");
            Assert.Single(rig.Backend.Groups);
            await rig.RunAsync("uy");
            Assert.Empty(rig.Backend.Groups);
        }
    }
}
