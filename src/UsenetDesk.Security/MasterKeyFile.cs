using System.Security.Cryptography;
using System.Text;
using UsenetDesk.Core.Secrets;

namespace UsenetDesk.Security {
    /// <summary>
    /// The local master key: 32 random bytes in a file only the user can read (mode 0600).
    /// With a passphrase set, the file holds the key sealed by Argon2id and AES-256-GCM instead.
    /// </summary>
    public sealed class MasterKeyFile {
        private const string PlainTag = "UDKEY1";
        private const string SealedTag = "UDKEY1P";
        private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        private readonly string _path;
        private readonly Argon2Parameters _cost;

        public MasterKeyFile(string path, Argon2Parameters? cost = null) {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            _path = path;
            _cost = cost ?? Argon2Parameters.Default;
        }

        public bool Exists => File.Exists(_path);

        public bool IsPassphraseProtected => Exists && ReadLines().Tag == SealedTag;

        /// <summary>Returns the master key, creating a new random one on first use. A protected file needs its passphrase.</summary>
        public byte[] LoadOrCreate(string? passphrase = null) {
            if (!Exists) {
                var fresh = RandomNumberGenerator.GetBytes(Argon2Kdf.KeySize);
                Write(fresh, passphrase);
                return fresh;
            }

            var (tag, body) = ReadLines();
            switch (tag) {
                case PlainTag:
                    return Decode(body);
                case SealedTag:
                    if (string.IsNullOrEmpty(passphrase)) {
                        throw new SecretException("The secrets are locked with a passphrase. Enter it to continue.");
                    }

                    return PassphraseCipher.Open(body, passphrase);
                default:
                    throw new SecretException("The master key file is not in a format this version understands.");
            }
        }

        /// <summary>Adds, changes or removes (newPassphrase null) the passphrase. The key itself stays the same.</summary>
        public void SetPassphrase(string? currentPassphrase, string? newPassphrase) {
            var key = LoadOrCreate(currentPassphrase);
            try {
                Write(key, newPassphrase);
            } finally {
                Array.Clear(key);
            }
        }

        private void Write(byte[] key, string? passphrase) {
            var body = string.IsNullOrEmpty(passphrase)
                ? PlainTag + "\n" + Convert.ToBase64String(key) + "\n"
                : SealedTag + "\n" + PassphraseCipher.Seal(key, passphrase, _cost) + "\n";

            var directory = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(directory)) {
                Directory.CreateDirectory(directory);
            }

            var temp = _path + ".tmp";
            File.Delete(temp);
            using (var stream = new FileStream(temp, new FileStreamOptions {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                UnixCreateMode = PrivateFile,
            })) {
                stream.Write(Encoding.UTF8.GetBytes(body));
            }

            File.Move(temp, _path, overwrite: true);
            File.SetUnixFileMode(_path, PrivateFile);
        }

        private (string Tag, string Body) ReadLines() {
            var lines = File.ReadAllLines(_path);
            if (lines.Length < 2) {
                throw new SecretException("The master key file is damaged. Restore it from a backup, or remove it to start with new secrets (saved passwords will need re-entering).");
            }

            return (lines[0].Trim(), lines[1].Trim());
        }

        private static byte[] Decode(string body) {
            var key = SealedFormat.FromBase64(body);
            if (key.Length != Argon2Kdf.KeySize) {
                throw new SecretException("The master key file is damaged.");
            }

            return key;
        }
    }
}
