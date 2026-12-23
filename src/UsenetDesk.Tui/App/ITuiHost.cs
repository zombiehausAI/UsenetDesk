using UsenetDesk.Tui.Backend;
using UsenetDesk.Tui.Rendering;

namespace UsenetDesk.Tui.App {
    /// <summary>What a view may ask of the application around it.</summary>
    public interface ITuiHost {
        ITuiBackend Backend { get; }

        IExternalTools Tools { get; }

        TuiPalette Palette { get; }

        string CacheDirectory { get; }

        void Push(View view);

        /// <summary>Closes the current view and returns to the one beneath it. Closing the last view quits.</summary>
        void Pop();

        void Quit();

        void ShowInfo(string message);

        void ShowError(string message);

        /// <summary>Shows a message while slow work runs, then clears it. Failures become a readable error line instead of a crash.</summary>
        Task<bool> RunAsync(string message, Func<CancellationToken, Task> work);

        /// <summary>Hands the whole terminal to another program for a while.</summary>
        Task SuspendAsync(Func<Task> action);
    }
}
