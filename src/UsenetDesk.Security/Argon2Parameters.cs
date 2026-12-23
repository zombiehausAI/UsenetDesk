using UsenetDesk.Core.Secrets;

namespace UsenetDesk.Security {
    /// <summary>Argon2id cost settings. They travel inside every sealed value, so they can be raised later without breaking old data.</summary>
    public sealed record Argon2Parameters(int MemoryKiB, int Iterations, int Parallelism) {
        /// <summary>64 MiB, 3 passes, 4 lanes: a sound interactive default.</summary>
        public static Argon2Parameters Default { get; } = new(65536, 3, 4);

        public const int MaxMemoryKiB = 1048576;
        public const int MaxIterations = 20;
        public const int MaxParallelism = 16;

        /// <summary>Rejects values read from a file that could exhaust memory or time.</summary>
        public void Validate() {
            if (MemoryKiB is < 8 or > MaxMemoryKiB || Iterations is < 1 or > MaxIterations || Parallelism is < 1 or > MaxParallelism) {
                throw new SecretException("The protected data has unusable key-derivation settings. It may be damaged.");
            }
        }
    }
}
