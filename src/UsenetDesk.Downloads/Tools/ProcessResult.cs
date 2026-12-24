namespace UsenetDesk.Downloads.Tools {
    public sealed record ProcessResult(int ExitCode, string Output, bool TimedOut);
}
