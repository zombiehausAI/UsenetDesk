using System.Diagnostics;

namespace UsenetDesk.Tui.App {
    public sealed class ExternalTools : IExternalTools {
        public async Task<bool> EditAsync(string path, CancellationToken cancellationToken) {
            var command = (Environment.GetEnvironmentVariable("VISUAL") ?? Environment.GetEnvironmentVariable("EDITOR") ?? "nano")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (command.Length == 0) {
                return false;
            }

            var info = new ProcessStartInfo(command[0]) { UseShellExecute = false };
            foreach (var argument in command.Skip(1)) {
                info.ArgumentList.Add(argument);
            }

            info.ArgumentList.Add(path);
            try {
                // No timeout: the editor is the user's own interactive session, not a helper tool.
                using var process = Process.Start(info);
                if (process is null) {
                    return false;
                }

                await process.WaitForExitAsync(cancellationToken);
                return true;
            } catch (System.ComponentModel.Win32Exception) {
                return false;
            }
        }

        public bool Open(string path) {
            var info = new ProcessStartInfo("xdg-open") {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            info.ArgumentList.Add(path);
            try {
                // Not awaited on purpose: the viewer outlives this call. Disposing the handle does not stop the program.
                using var process = Process.Start(info);
                return process is not null;
            } catch (System.ComponentModel.Win32Exception) {
                return false;
            }
        }
    }
}
