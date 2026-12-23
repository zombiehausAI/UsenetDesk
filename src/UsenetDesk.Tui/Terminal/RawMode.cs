using System.Runtime.InteropServices;

namespace UsenetDesk.Tui.Terminal {
    /// <summary>Switches the terminal to raw mode and back, through the C library, because .NET offers no way to read bare escape sequences.</summary>
    internal sealed partial class RawMode : IDisposable {
        // struct termios is 60 bytes on Linux x64; the extra room guards against other layouts.
        private const int BufferSize = 256;
        private readonly byte[] _original = new byte[BufferSize];
        private bool _active;

        [LibraryImport("libc", SetLastError = true)]
        private static partial int tcgetattr(int fd, byte[] termios);

        [LibraryImport("libc", SetLastError = true)]
        private static partial int tcsetattr(int fd, int actions, byte[] termios);

        [LibraryImport("libc")]
        private static partial void cfmakeraw(byte[] termios);

        [LibraryImport("libc", SetLastError = true)]
        private static partial int poll(byte[] fds, ulong count, int timeoutMilliseconds);

        /// <summary>Waits briefly for input, so the reader can notice a pause instead of swallowing a key meant for an editor.</summary>
        public static bool InputReady(int timeoutMilliseconds) {
            var fds = new byte[8];
            fds[4] = 1;
            return poll(fds, 1, timeoutMilliseconds) > 0;
        }

        public bool Enter() {
            if (_active) {
                return true;
            }

            if (tcgetattr(0, _original) != 0) {
                return false;
            }

            var raw = (byte[])_original.Clone();
            cfmakeraw(raw);
            _active = tcsetattr(0, 0, raw) == 0;
            return _active;
        }

        public void Leave() {
            if (_active) {
                _ = tcsetattr(0, 0, _original);
                _active = false;
            }
        }

        public void Dispose() {
            Leave();
        }
    }
}
