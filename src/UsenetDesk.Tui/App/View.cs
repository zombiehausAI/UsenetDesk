using UsenetDesk.Tui.Rendering;
using UsenetDesk.Tui.Terminal;

namespace UsenetDesk.Tui.App {
    public abstract class View {
        public abstract string Title { get; }

        /// <summary>The key hints shown at the bottom, so nothing has to be memorised.</summary>
        public abstract string Hints { get; }

        public abstract void Draw(Canvas canvas, TuiPalette palette);

        public abstract Task HandleKeyAsync(Key key, ITuiHost host);

        /// <summary>Called when the view first appears and again when a view above it closes, so lists stay current.</summary>
        public virtual Task ShownAsync(ITuiHost host) {
            return Task.CompletedTask;
        }
    }
}
