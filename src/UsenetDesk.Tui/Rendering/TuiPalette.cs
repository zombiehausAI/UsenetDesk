using UsenetDesk.Core.Theming;

namespace UsenetDesk.Tui.Rendering {
    /// <summary>The styles the views use, all derived from the theme. Views never pick colours themselves.</summary>
    public sealed class TuiPalette {
        public TuiPalette(Theme theme, ColorMode mode) {
            var c = theme.Colors;
            var background = Rgb.Parse(c.Background, new Rgb(0, 0, 0));
            var surface = Rgb.Parse(c.Surface, background);
            var text = Rgb.Parse(c.Text, new Rgb(255, 255, 255));
            var muted = Rgb.Parse(c.TextMuted, text);
            var noColor = mode == ColorMode.None;
            Normal = new Style(text, background);
            Muted = new Style(muted, background, Dim: noColor);
            Bar = new Style(Rgb.Parse(c.AccentText, text), Rgb.Parse(c.Accent, surface), Bold: true, Reverse: noColor);
            Selected = new Style(Rgb.Parse(c.SelectionText, text), Rgb.Parse(c.Selection, surface), Bold: noColor, Reverse: noColor);
            Unread = new Style(text, background, Bold: true);
            Quote = new Style(muted, background, Dim: noColor);
            Link = new Style(Rgb.Parse(c.Link, text), background);
            Error = new Style(Rgb.Parse(c.Danger, text), background, Bold: true);
            Warning = new Style(Rgb.Parse(c.Warning, text), background, Bold: true);
            Success = new Style(Rgb.Parse(c.Success, text), background);
            Border = new Style(Rgb.Parse(c.Border, muted), background);
            Input = new Style(text, surface, Reverse: noColor);
        }

        public Style Normal { get; }

        public Style Muted { get; }

        public Style Bar { get; }

        public Style Selected { get; }

        public Style Unread { get; }

        public Style Quote { get; }

        public Style Link { get; }

        public Style Error { get; }

        public Style Warning { get; }

        public Style Success { get; }

        public Style Border { get; }

        public Style Input { get; }
    }
}
