using UsenetDesk.Client;

namespace UsenetDesk.UI.State {
    public static class FailureReader {
        /// <summary>Turns an exception from the daemon client into a message. Returns null for exceptions that are not ours to explain.</summary>
        public static Failure? From(Exception exception) {
            return exception switch {
                DaemonUnavailableException => new Failure("UsenetDesk's background service is not running. It will be started again when you try once more.", true),
                HttpRequestException => new Failure("Could not reach UsenetDesk's background service. Try again in a moment.", true),
                DaemonApiException api when api.IsLocked => new Failure("Your saved passwords are locked. Unlock them in Settings, then try again.", false),
                DaemonApiException api => new Failure(api.Problem.Detail, false),
                TaskCanceledException => new Failure("That took too long and was stopped. Try again.", false),
                _ => null,
            };
        }
    }
}
