using System.Text;
using UsenetDesk.Nntp.Errors;

namespace UsenetDesk.Nntp.Protocol {
    /// <summary>Line and block framing over a stream: CRLF lines, dot-terminated blocks, dot-unstuffing, and size guards.</summary>
    public sealed class NntpWire : IAsyncDisposable {
        public const int MaxLineBytes = 64 * 1024;
        public const long DefaultMaxBlockBytes = 64L * 1024 * 1024;

        private readonly Stream _stream;
        private readonly byte[] _buffer = new byte[16 * 1024];
        private int _start;
        private int _end;

        public NntpWire(Stream stream) {
            _stream = stream;
        }

        public async Task WriteLineAsync(string line, CancellationToken cancellationToken) {
            if (line.Contains('\r', StringComparison.Ordinal) || line.Contains('\n', StringComparison.Ordinal)) {
                throw new ArgumentException("A command must be a single line.", nameof(line));
            }

            await WriteRawAsync(Encoding.UTF8.GetBytes(line + "\r\n"), cancellationToken);
        }

        public async Task WriteRawAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken) {
            await _stream.WriteAsync(data, cancellationToken);
            await _stream.FlushAsync(cancellationToken);
        }

        /// <summary>Reads one line without its CRLF (a bare LF is accepted too). Returns raw bytes so binary data survives.</summary>
        public async Task<byte[]> ReadLineBytesAsync(CancellationToken cancellationToken) {
            var line = new MemoryStream();
            while (true) {
                if (_start == _end) {
                    _start = 0;
                    _end = await _stream.ReadAsync(_buffer, cancellationToken);
                    if (_end == 0) {
                        throw new NntpException("The server closed the connection unexpectedly.", new EndOfStreamException());
                    }
                }

                var span = _buffer.AsSpan(_start, _end - _start);
                var newline = span.IndexOf((byte)'\n');
                if (newline < 0) {
                    line.Write(span);
                    _start = _end;
                } else {
                    line.Write(span[..newline]);
                    _start += newline + 1;
                    break;
                }

                if (line.Length > MaxLineBytes) {
                    throw new NntpException("The server sent a line that is far too long. The connection was dropped.", new InvalidDataException());
                }
            }

            var bytes = line.ToArray();
            return bytes.Length > 0 && bytes[^1] == (byte)'\r' ? bytes[..^1] : bytes;
        }

        public async Task<string> ReadLineAsync(CancellationToken cancellationToken) {
            return Encoding.UTF8.GetString(await ReadLineBytesAsync(cancellationToken));
        }

        public async Task<NntpResponse> ReadResponseAsync(CancellationToken cancellationToken) {
            var line = await ReadLineAsync(cancellationToken);
            if (line.Length < 3 || !int.TryParse(line.AsSpan(0, 3), out var code)) {
                throw new NntpException("The server sent something that is not NNTP. Check the host and port.", new InvalidDataException(line.Length > 80 ? line[..80] : line));
            }

            return new NntpResponse(code, line.Length > 4 ? line[4..] : string.Empty);
        }

        /// <summary>Reads a multi-line block up to the lone "." line, undoing dot-stuffing. Lines are joined with CRLF.</summary>
        public async Task<byte[]> ReadBlockAsync(long maxBytes, CancellationToken cancellationToken) {
            var block = new MemoryStream();
            while (true) {
                var line = await ReadLineBytesAsync(cancellationToken);
                if (line.Length == 1 && line[0] == (byte)'.') {
                    return block.ToArray();
                }

                var content = line.Length >= 2 && line[0] == (byte)'.' && line[1] == (byte)'.' ? line.AsSpan(1) : line.AsSpan();
                block.Write(content);
                block.WriteByte((byte)'\r');
                block.WriteByte((byte)'\n');
                if (block.Length > maxBytes) {
                    throw new NntpException("The server sent more data than expected. The connection was dropped.", new InvalidDataException());
                }
            }
        }

        public ValueTask DisposeAsync() {
            return _stream.DisposeAsync();
        }
    }
}
