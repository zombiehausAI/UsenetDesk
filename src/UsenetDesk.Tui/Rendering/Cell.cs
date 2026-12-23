namespace UsenetDesk.Tui.Rendering {
    /// <summary>One screen cell. A wide character fills its cell and leaves the next one with empty text.</summary>
    public readonly record struct Cell(string Text, Style Style);
}
