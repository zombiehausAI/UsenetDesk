namespace UsenetDesk.Core.Theming {
    /// <summary>The theme to use plus anything wrong with the file, in plain language. Problems is empty when the file was fine.</summary>
    public sealed record ThemeLoadResult(Theme Theme, IReadOnlyList<string> Problems);
}
