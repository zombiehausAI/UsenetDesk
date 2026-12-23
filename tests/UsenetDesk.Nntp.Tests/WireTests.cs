using System.Text;
using UsenetDesk.Nntp.Errors;
using UsenetDesk.Nntp.Protocol;

namespace UsenetDesk.Nntp.Tests {
    public sealed class WireTests {
        private static NntpWire WireOver(string text) {
            return new NntpWire(new MemoryStream(Encoding.Latin1.GetBytes(text)));
        }

        [Fact]
        public async Task ResponseIsSplitIntoCodeAndText() {
            var response = await WireOver("211 5 1 5 test.group\r\n").ReadResponseAsync(CancellationToken.None);

            Assert.Equal(211, response.Code);
            Assert.Equal("5 1 5 test.group", response.Text);
        }

        [Fact]
        public async Task GarbageIsNotMistakenForNntp() {
            await Assert.ThrowsAsync<NntpException>(() => WireOver("<html>nope\r\n").ReadResponseAsync(CancellationToken.None));
        }

        [Fact]
        public async Task BlockIsUnstuffedAndStopsAtTheLoneDot() {
            var block = await WireOver("line one\r\n..dotted\r\n...\r\n.\r\nignored\r\n").ReadBlockAsync(1000, CancellationToken.None);

            Assert.Equal("line one\r\n.dotted\r\n..\r\n", Encoding.Latin1.GetString(block));
        }

        [Fact]
        public async Task BareLineFeedsAreAccepted() {
            var block = await WireOver("a\nb\n.\n").ReadBlockAsync(1000, CancellationToken.None);

            Assert.Equal("a\r\nb\r\n", Encoding.Latin1.GetString(block));
        }

        [Fact]
        public async Task BinaryBytesSurviveABlock() {
            var bytes = new byte[] { 0x80, 0xFF, 0x00, (byte)'\r', (byte)'\n', (byte)'.', (byte)'\r', (byte)'\n' };
            var block = await new NntpWire(new MemoryStream(bytes)).ReadBlockAsync(1000, CancellationToken.None);

            Assert.Equal([0x80, 0xFF, 0x00, (byte)'\r', (byte)'\n'], block);
        }

        [Fact]
        public async Task OversizedBlocksAreRefused() {
            var big = string.Concat(Enumerable.Repeat("0123456789\r\n", 100)) + ".\r\n";

            await Assert.ThrowsAsync<NntpException>(() => WireOver(big).ReadBlockAsync(200, CancellationToken.None));
        }

        [Fact]
        public async Task EndlessLinesAreRefused() {
            var stream = new MemoryStream(new byte[NntpWire.MaxLineBytes + 5000]);

            await Assert.ThrowsAsync<NntpException>(() => new NntpWire(stream).ReadLineAsync(CancellationToken.None));
        }

        [Fact]
        public async Task ClosedConnectionIsReportedFriendly() {
            var error = await Assert.ThrowsAsync<NntpException>(() => WireOver("partial").ReadLineAsync(CancellationToken.None));

            Assert.Contains("closed the connection", error.Message, StringComparison.Ordinal);
        }

        [Fact]
        public async Task CommandsCannotContainLineBreaks() {
            await Assert.ThrowsAsync<ArgumentException>(() => WireOver(string.Empty).WriteLineAsync("GROUP a\r\nPOST", CancellationToken.None));
        }

        [Fact]
        public void PostingIsDotStuffedAndTerminated() {
            var encoded = Encoding.UTF8.GetString(PostEncoder.Encode("Subject: x\n\n.leading dot\nplain\n"));

            Assert.Equal("Subject: x\r\n\r\n..leading dot\r\nplain\r\n.\r\n", encoded);
        }

        [Fact]
        public void PostingNormalizesLineEndings() {
            var encoded = Encoding.UTF8.GetString(PostEncoder.Encode("a\r\nb\rc\n"));

            Assert.Equal("a\r\nb\r\nc\r\n.\r\n", encoded);
        }
    }
}
