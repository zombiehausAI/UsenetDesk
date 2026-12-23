using System.Net;
using UsenetDesk.Core.Api;

namespace UsenetDesk.Client {
    /// <summary>The daemon refused or failed a request. Title says what happened; Detail says what to do next.</summary>
    public sealed class DaemonApiException : Exception {
        public DaemonApiException(HttpStatusCode status, ProblemInfo problem)
            : base($"{problem.Title}. {problem.Detail}") {
            Status = status;
            Problem = problem;
        }

        public HttpStatusCode Status { get; }

        public ProblemInfo Problem { get; }

        /// <summary>True when the stored secrets are locked and the user must enter the passphrase.</summary>
        public bool IsLocked => Status == HttpStatusCode.Locked;
    }
}
