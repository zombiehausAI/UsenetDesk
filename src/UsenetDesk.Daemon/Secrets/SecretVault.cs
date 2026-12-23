using UsenetDesk.Core.Secrets;
using UsenetDesk.Security;

namespace UsenetDesk.Daemon.Secrets {
    /// <summary>
    /// Holds the unlocked secret store. If the master key is passphrase-protected, the vault stays locked
    /// until a front end supplies the passphrase.
    /// </summary>
    public sealed class SecretVault : IDisposable {
        private readonly MasterKeyFile _keyFile;
        private readonly object _gate = new();
        private AesGcmSecretStore? _store;

        public SecretVault(MasterKeyFile keyFile) {
            _keyFile = keyFile;
            TryUnlock(null);
        }

        public bool IsLocked => _store is null;

        /// <summary>The secret store. Throws a friendly error while locked.</summary>
        public ISecretStore Store => _store ?? throw new SecretException("Secrets are locked. Enter your passphrase to continue.");

        /// <summary>Returns true when the vault is now unlocked. A wrong passphrase returns false and leaves it locked.</summary>
        public bool TryUnlock(string? passphrase) {
            lock (_gate) {
                if (_store is not null) {
                    return true;
                }

                try {
                    var key = _keyFile.LoadOrCreate(passphrase);
                    try {
                        _store = new AesGcmSecretStore(key);
                    } finally {
                        Array.Clear(key);
                    }

                    return true;
                } catch (SecretException) {
                    return false;
                }
            }
        }

        public void Dispose() {
            _store?.Dispose();
        }
    }
}
