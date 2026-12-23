using System.Text;
using Konscious.Security.Cryptography;

namespace UsenetDesk.Security {
    /// <summary>Turns a passphrase into a 256-bit key with Argon2id.</summary>
    public static class Argon2Kdf {
        public const int KeySize = 32;
        public const int SaltSize = 16;

        public static byte[] DeriveKey(string passphrase, byte[] salt, Argon2Parameters parameters) {
            ArgumentException.ThrowIfNullOrEmpty(passphrase);
            parameters.Validate();

            var password = Encoding.UTF8.GetBytes(passphrase);
            try {
                using var argon = new Argon2id(password) {
                    Salt = salt,
                    MemorySize = parameters.MemoryKiB,
                    Iterations = parameters.Iterations,
                    DegreeOfParallelism = parameters.Parallelism,
                };
                return argon.GetBytes(KeySize);
            } finally {
                Array.Clear(password);
            }
        }
    }
}
