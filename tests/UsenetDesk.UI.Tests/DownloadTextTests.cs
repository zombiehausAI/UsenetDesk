using UsenetDesk.Core.Api;
using UsenetDesk.Core.Downloads;
using UsenetDesk.UI.State;

namespace UsenetDesk.UI.Tests {
    public sealed class DownloadTextTests {
        private static DownloadDto Job(DownloadState state, long done, long total) {
            return new DownloadDto(Guid.NewGuid(), "x", state, total, done, 0, string.Empty, true, DateTimeOffset.UtcNow, null, string.Empty);
        }

        [Fact]
        public void ProgressIsAPercentageOfTheTotal() {
            Assert.Equal(62, DownloadText.Percent(Job(DownloadState.Downloading, 620, 1000)));
            Assert.Equal(0, DownloadText.Percent(Job(DownloadState.Downloading, 5, 0)));
            Assert.Equal(100, DownloadText.Percent(Job(DownloadState.Unpacking, 1000, 1000)));
        }

        [Fact]
        public void TheStatusLineSaysWhatIsHappening() {
            var line = DownloadText.Status(Job(DownloadState.Downloading, 3_800_000_000, 6_100_000_000), DateTimeOffset.UtcNow);

            Assert.Equal("Downloading · 3.8 GB of 6.1 GB · 62%", line);
        }

        [Theory]
        [InlineData(0L, "0 B")]
        [InlineData(1500L, "1.5 KB")]
        [InlineData(48_000_000L, "48 MB")]
        [InlineData(6_100_000_000L, "6.1 GB")]
        public void SizesAreReadable(long bytes, string expected) {
            Assert.Equal(expected, ByteSize.Format(bytes));
        }

        [Fact]
        public void TimesAreRelative() {
            var now = DateTimeOffset.UtcNow;

            Assert.Equal("just now", RelativeTime.Format(now, now));
            Assert.Equal("3 days ago", RelativeTime.Format(now.AddDays(-3), now));
            Assert.Equal("1 hour ago", RelativeTime.Format(now.AddHours(-1), now));
            Assert.Equal("yesterday", RelativeTime.Format(now.AddHours(-30), now));
        }
    }
}
