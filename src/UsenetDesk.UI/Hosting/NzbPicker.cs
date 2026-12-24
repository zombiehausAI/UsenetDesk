using Photino.NET;

namespace UsenetDesk.UI.Hosting {
    /// <summary>The system's own "open file" dialog, for choosing an NZB file. The window is attached once it exists.</summary>
    public sealed class NzbPicker {
        private PhotinoWindow? _window;

        public void Attach(PhotinoWindow window) {
            _window = window;
        }

        /// <summary>Returns the chosen path, or null when the dialog was cancelled.</summary>
        public async Task<string?> PickAsync() {
            if (_window is null) {
                return null;
            }

            var chosen = await _window.ShowOpenFileAsync("Choose an NZB file", null, false, [("NZB files", ["nzb"]), ("All files", ["*"])]);
            return chosen is { Length: > 0 } ? chosen[0] : null;
        }
    }
}
