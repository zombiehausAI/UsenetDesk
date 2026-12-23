namespace UsenetDesk.Tui.Rendering {
    public readonly record struct Style(Rgb Foreground, Rgb Background, bool Bold = false, bool Reverse = false, bool Dim = false);
}
