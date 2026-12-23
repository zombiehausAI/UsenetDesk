using UsenetDesk.Daemon.Reading;

namespace UsenetDesk.Daemon.Tests {
    public class AttachmentNameTests {
        [Theory]
        [InlineData("../../etc/passwd", "passwd")]
        [InlineData("C:\\temp\\evil.png", "evil.png")]
        [InlineData("a:b*c?.jpg", "abc.jpg")]
        [InlineData("..", "attachment")]
        [InlineData("", "attachment")]
        public void SafeFileNameRemovesPathsAndUnsafeCharacters(string input, string expected) {
            Assert.Equal(expected, MessageParser.SafeFileName(input));
        }

        [Fact]
        public void SafeFileNameLimitsLength() {
            Assert.Equal(120, MessageParser.SafeFileName(new string('a', 300)).Length);
        }
    }
}
