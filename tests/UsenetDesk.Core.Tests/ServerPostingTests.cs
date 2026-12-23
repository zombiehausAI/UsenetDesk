using UsenetDesk.Core.Servers;

namespace UsenetDesk.Core.Tests {
    public sealed class ServerPostingTests {
        [Theory]
        [InlineData(PostingMode.Auto, PostingCapability.Allowed, true, true)]
        [InlineData(PostingMode.Auto, PostingCapability.Prohibited, true, false)]
        [InlineData(PostingMode.Auto, PostingCapability.Unknown, true, false)]
        [InlineData(PostingMode.Enabled, PostingCapability.Prohibited, true, true)]
        [InlineData(PostingMode.Disabled, PostingCapability.Allowed, true, false)]
        [InlineData(PostingMode.Enabled, PostingCapability.Allowed, false, false)]
        public void CanPostFollowsTheModeAndTheServerReport(PostingMode mode, PostingCapability capability, bool enabled, bool expected) {
            var server = new Server { PostingMode = mode, PostingCapability = capability, Enabled = enabled };

            Assert.Equal(expected, server.CanPost);
        }

        [Fact]
        public void NewIdsAreTimeOrdered() {
            var first = new Server().Id;
            Thread.Sleep(2);
            var second = new Server().Id;

            Assert.True(first.CompareTo(second) < 0 || first.ToString().CompareTo(second.ToString()) < 0);
            Assert.Equal(7, second.Version);
        }
    }
}
