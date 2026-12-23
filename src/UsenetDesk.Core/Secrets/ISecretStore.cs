namespace UsenetDesk.Core.Secrets {
    /// <summary>
    /// Encrypts small secrets (passwords, API keys) for storage in the database or configuration.
    /// The context string (for example "server:1234:password") is bound to the ciphertext, so a value
    /// copied to another field will not decrypt.
    /// </summary>
    public interface ISecretStore {
        string Protect(string plaintext, string context);

        string Unprotect(string protectedValue, string context);
    }
}
