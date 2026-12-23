namespace UsenetDesk.Security.Tests {
    internal static class TestCost {
        /// <summary>Cheap Argon2 settings so tests stay fast. Production uses Argon2Parameters.Default.</summary>
        public static readonly Argon2Parameters Fast = new(64, 1, 1);
    }
}
