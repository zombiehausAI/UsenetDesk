using UsenetDesk.Tui.Rendering;

namespace UsenetDesk.Tui.Terminal {
    /// <summary>The screen and keyboard. Tests provide a scripted one, so the interface exists for testing.</summary>
    public interface ITerminal {
        int Width { get; }

        int Height { get; }

        /// <summary>Shows a finished frame.</summary>
        void Present(ScreenBuffer buffer);

        /// <summary>Waits for the next key. Returns null when the terminal is gone or the script has ended.</summary>
        Task<Key?> ReadKeyAsync(CancellationToken cancellationToken);

        /// <summary>Gives the real terminal back (for an editor or viewer), runs the action, then takes it over again.</summary>
        Task SuspendAsync(Func<Task> action);
    }
}
