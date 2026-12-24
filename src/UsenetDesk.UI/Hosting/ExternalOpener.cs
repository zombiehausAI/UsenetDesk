using System.Diagnostics;

namespace UsenetDesk.UI.Hosting {
    /// <summary>Hands links and files to the system's own programs. Only after the user clicked, and only for schemes that are safe to open.</summary>
    public static class ExternalOpener {
        public static bool OpenLink(string url) {
            return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https" or "mailto" && Start(uri.AbsoluteUri);
        }

        public static bool OpenFile(string path) {
            return File.Exists(path) && Start(path);
        }

        public static bool OpenFolder(string path) {
            return Directory.Exists(path) && Start(path);
        }

        private static bool Start(string target) {
            var info = new ProcessStartInfo("xdg-open") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
            info.ArgumentList.Add(target);
            try {
                using var process = Process.Start(info);
                return process is not null;
            } catch (System.ComponentModel.Win32Exception) {
                return false;
            }
        }
    }
}
