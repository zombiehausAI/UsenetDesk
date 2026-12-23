using UsenetDesk.Core.Api;
using UsenetDesk.Core.Groups;

namespace UsenetDesk.Tui.Tests {
    public class PostingFlowTests {
        private static TestRig Rig() {
            var rig = new TestRig();
            rig.Backend.Servers.Add(new ServerDto(Guid.NewGuid(), "s", "h", 563, true, "u", true, 0, 5, 0, false, true, default, default, string.Empty, true));
            rig.Backend.Groups.Add(new GroupDto(Guid.NewGuid(), "comp.test", string.Empty, true, GroupSection.Discussions, 0, null, PostingStatus.Allowed));
            rig.Backend.Identities.Add(new IdentityDto(Guid.NewGuid(), "me", "Me", "me@example.invalid", string.Empty, true));
            rig.Tools.Edit = text => text.Replace("Subject: ", "Subject: Hello", StringComparison.Ordinal) + "body text";
            return rig;
        }

        [Fact]
        public async Task NothingIsSentUntilYIsPressedInThePreview() {
            using var rig = Rig();
            var terminal = await rig.RunAsync("n");
            Assert.Empty(rig.Backend.Sent);
            Assert.Contains("Preview before posting", terminal.Screen, StringComparison.Ordinal);
            Assert.Contains("y send", terminal.Screen, StringComparison.Ordinal);
            Assert.Equal(("comp.test", "Hello", "body text"), Assert.Single(rig.Backend.SavedDrafts));
        }

        [Fact]
        public async Task PressingYSendsAndEnterDoesNot() {
            using var rig = Rig();
            await rig.RunAsync("n<enter>");
            Assert.Empty(rig.Backend.Sent);

            var terminal = await rig.RunAsync("ny");
            Assert.Single(rig.Backend.Sent);
            Assert.Contains("Posted through Test server", terminal.Screen, StringComparison.Ordinal);
        }

        [Fact]
        public async Task EscapeKeepsTheDraftWithoutSending() {
            using var rig = Rig();
            var terminal = await rig.RunAsync("n<esc>");
            Assert.Empty(rig.Backend.Sent);
            Assert.Empty(rig.Backend.DeletedDrafts);
            Assert.Contains("Draft kept", terminal.Screen, StringComparison.Ordinal);
        }

        [Fact]
        public async Task ABlockedPostCannotBeSent() {
            using var rig = Rig();
            rig.Backend.CanSend = false;
            var terminal = await rig.RunAsync("ny");
            Assert.Empty(rig.Backend.Sent);
            Assert.Contains("Problem: The subject is empty.", terminal.Screen, StringComparison.Ordinal);
        }

        [Fact]
        public async Task LeavingTheEditorUntouchedDiscardsTheDraft() {
            using var rig = Rig();
            rig.Tools.Edit = null;
            var terminal = await rig.RunAsync("n");
            Assert.Single(rig.Backend.DeletedDrafts);
            Assert.Empty(rig.Backend.SavedDrafts);
            Assert.Contains("Nothing was written", terminal.Screen, StringComparison.Ordinal);
        }

        [Fact]
        public async Task MissingEditorGivesAnActionableMessage() {
            using var rig = Rig();
            rig.Tools.EditorAvailable = false;
            var terminal = await rig.RunAsync("n");
            Assert.Contains("EDITOR", terminal.Screen, StringComparison.Ordinal);
        }

        [Fact]
        public async Task PostingWithoutAnIdentityAsksForOneFirst() {
            using var rig = Rig();
            rig.Backend.Identities.Clear();
            var terminal = await rig.RunAsync("n");
            Assert.Contains("Who are you when you post?", terminal.Screen, StringComparison.Ordinal);
            Assert.Empty(rig.Backend.SavedDrafts);
        }

        [Fact]
        public async Task ComposeFileIsRemovedAfterwards() {
            using var rig = Rig();
            await rig.RunAsync("n");
            var folder = Path.Combine(rig.CacheDirectory, "compose");
            Assert.Empty(Directory.GetFiles(folder));
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(folder));
        }
    }
}
