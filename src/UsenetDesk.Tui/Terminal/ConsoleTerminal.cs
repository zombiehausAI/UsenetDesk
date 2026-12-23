using System.Threading.Channels;
using UsenetDesk.Tui.Rendering;

namespace UsenetDesk.Tui.Terminal {
    /// <summary>The real terminal: alternate screen, raw keys on stdin, ANSI output on stdout.</summary>
    public sealed class ConsoleTerminal : ITerminal, IDisposable {
        private readonly AnsiRenderer _renderer;
        private readonly RawMode _raw = new();
        private readonly Channel<Key> _keys = Channel.CreateUnbounded<Key>();
        private readonly CancellationTokenSource _stop = new();
        private readonly Stream _input = Console.OpenStandardInput();
        private Task? _reader;
        private volatile bool _paused;

        public ConsoleTerminal(ColorMode mode) {
            _renderer = new AnsiRenderer(mode);
        }

        public int Width => Console.WindowWidth > 0 ? Console.WindowWidth : 80;

        public int Height => Console.WindowHeight > 0 ? Console.WindowHeight : 24;

        public bool Start() {
            if (!_raw.Enter()) {
                return false;
            }

            Console.Write("\u001b[?1049h\u001b[?25l");
            _reader = Task.Run(ReadLoopAsync);
            return true;
        }

        public void Present(ScreenBuffer buffer) {
            var frame = _renderer.Render(buffer);
            if (frame.Length > 0) {
                Console.Write(frame);
            }
        }

        public async Task<Key?> ReadKeyAsync(CancellationToken cancellationToken) {
            try {
                return await _keys.Reader.ReadAsync(cancellationToken);
            } catch (ChannelClosedException) {
                return null;
            }
        }

        public async Task SuspendAsync(Func<Task> action) {
            _paused = true;
            await Task.Delay(150);
            Console.Write("\u001b[?25h\u001b[?1049l");
            _raw.Leave();
            try {
                await action();
            } finally {
                _ = _raw.Enter();
                Console.Write("\u001b[?1049h\u001b[?25l");
                _renderer.Invalidate();
                _paused = false;
            }
        }

        public void Dispose() {
            _stop.Cancel();
            Console.Write("\u001b[?25h\u001b[?1049l\u001b[0m");
            _raw.Dispose();
            _stop.Dispose();
        }

        private async Task ReadLoopAsync() {
            var buffer = new byte[256];
            try {
                while (!_stop.IsCancellationRequested) {
                    if (_paused || !RawMode.InputReady(100)) {
                        await Task.Delay(10, _stop.Token);
                        continue;
                    }

                    var count = await _input.ReadAsync(buffer, _stop.Token);
                    if (count == 0) {
                        break;
                    }

                    foreach (var key in KeyParser.Parse(buffer.AsSpan(0, count))) {
                        await _keys.Writer.WriteAsync(key, _stop.Token);
                    }
                }
            } catch (OperationCanceledException) {
                // Shutting down.
            } finally {
                _keys.Writer.TryComplete();
            }
        }
    }
}
