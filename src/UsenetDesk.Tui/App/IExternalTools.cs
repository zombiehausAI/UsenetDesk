namespace UsenetDesk.Tui.App {
    /// <summary>Programs outside UsenetDesk: the user's editor and the system's file opener. Tests replace it.</summary>
    public interface IExternalTools {
        /// <summary>Runs the user's editor on a file and waits until it closes. Returns false if no editor could be started.</summary>
        Task<bool> EditAsync(string path, CancellationToken cancellationToken);

        /// <summary>Opens a file with the system's default program, without waiting for it.</summary>
        bool Open(string path);
    }
}
