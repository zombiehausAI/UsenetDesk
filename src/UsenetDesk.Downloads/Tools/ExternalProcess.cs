using System.Diagnostics;
using System.Text;

namespace UsenetDesk.Downloads.Tools {
    /// <summary>Runs a helper program with an argument list (never through a shell), a time limit and a cap on how much output is kept.</summary>
    public static class ExternalProcess {
        private const int MaxOutputBytes = 8 * 1024 * 1024;

        public static async Task<ProcessResult> RunAsync(string executable, IReadOnlyList<string> arguments, string? workingDirectory, TimeSpan timeout, CancellationToken cancellationToken) {
            var info = new ProcessStartInfo(executable) {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
            };
            if (workingDirectory is not null) {
                info.WorkingDirectory = workingDirectory;
            }

            foreach (var argument in arguments) {
                info.ArgumentList.Add(argument);
            }

            using var process = new Process { StartInfo = info };
            var output = new StringBuilder();
            var gate = new object();
            void Collect(object _, DataReceivedEventArgs e) {
                if (e.Data is not null) {
                    lock (gate) {
                        if (output.Length < MaxOutputBytes) {
                            output.AppendLine(e.Data);
                        }
                    }
                }
            }

            process.OutputDataReceived += Collect;
            process.ErrorDataReceived += Collect;
            process.Start();
            process.StandardInput.Close();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            limit.CancelAfter(timeout);
            try {
                await process.WaitForExitAsync(limit.Token);
                // The parameterless wait lets the output readers finish before the text is read.
                process.WaitForExit();
                return new ProcessResult(process.ExitCode, Snapshot(output, gate), false);
            } catch (OperationCanceledException) {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync(CancellationToken.None);
                cancellationToken.ThrowIfCancellationRequested();
                return new ProcessResult(-1, Snapshot(output, gate), true);
            }
        }

        private static string Snapshot(StringBuilder output, object gate) {
            lock (gate) {
                return output.ToString();
            }
        }
    }
}
