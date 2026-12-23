using System.Security.Cryptography;
using System.Text;
using UsenetDesk.Core.Secrets;

namespace UsenetDesk.Security {
    /// <summary>
    /// Protects secrets with AES-256-GCM under a local master key. Every value gets a fresh random nonce,
    /// and the context is authenticated, so values cannot be moved between fields.
    /// </summary>
    public sealed class AesGcmSecretStore : ISecretStore, IDisposable {
        private const int NonceSize = 12;
        private const int TagSize = 16;

        private readonly byte[] _key;

        public AesGcmSecretStore(byte[] masterKey) {
            ArgumentNullException.ThrowIfNull(masterKey);
            if (masterKey.Length != Argon2Kdf.KeySize) {
                throw new ArgumentException("The master key must be 32 bytes.", nameof(masterKey));
            }

            _key = (byte[])masterKey.Clone();
        }

        public string Protect(string plaintext, string context) {
            ArgumentNullException.ThrowIfNull(plaintext);
            ArgumentException.ThrowIfNullOrEmpty(context);

            var data = Encoding.UTF8.GetBytes(plaintext);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var cipher = new byte[data.Length];
            var tag = new byte[TagSize];
            try {
                using var aes = new AesGcm(_key, TagSize);
                aes.Encrypt(nonce, data, cipher, tag, Encoding.UTF8.GetBytes(context));
                return SealedFormat.Join(SealedFormat.SecretTag, Convert.ToBase64String(nonce), Convert.ToBase64String(cipher), Convert.ToBase64String(tag));
            } finally {
                Array.Clear(data);
            }
        }

        public string Unprotect(string protectedValue, string context) {
            ArgumentException.ThrowIfNullOrEmpty(protectedValue);
            ArgumentException.ThrowIfNullOrEmpty(context);

            var fields = SealedFormat.Split(protectedValue, SealedFormat.SecretTag, 4);
            var nonce = SealedFormat.FromBase64(fields[1]);
            var cipher = SealedFormat.FromBase64(fields[2]);
            var tag = SealedFormat.FromBase64(fields[3]);
            if (nonce.Length != NonceSize || tag.Length != TagSize) {
                throw new SecretException("The protected value is damaged.");
            }

            var data = new byte[cipher.Length];
            try {
                using var aes = new AesGcm(_key, TagSize);
                aes.Decrypt(nonce, cipher, tag, data, Encoding.UTF8.GetBytes(context));
                return Encoding.UTF8.GetString(data);
            } catch (CryptographicException ex) {
                throw new SecretException("This secret cannot be unlocked. The master key may have changed, or the value was moved from another field. Enter it again.", ex);
            } finally {
                Array.Clear(data);
            }
        }

        public void Dispose() {
            Array.Clear(_key);
        }
    }
}
