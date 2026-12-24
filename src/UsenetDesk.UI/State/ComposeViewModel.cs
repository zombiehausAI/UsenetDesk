using UsenetDesk.Client;
using UsenetDesk.Core.Api;

namespace UsenetDesk.UI.State {
    /// <summary>Writing a reply or a new post: automatic draft saving, the preview with its checks, and the explicit send.</summary>
    public sealed class ComposeViewModel : ViewModelBase, IDisposable {
        private static readonly TimeSpan AutosaveDelay = TimeSpan.FromSeconds(1.5);
        private readonly IDeskBackend _backend;
        private DraftDto? _draft;
        private CancellationTokenSource? _pending;
        private Func<CancellationToken, Task<DraftDto>>? _create;

        public ComposeViewModel(IDeskBackend backend) {
            _backend = backend;
        }

        public void Dispose() {
            _pending?.Cancel();
            _pending?.Dispose();
        }

        public ComposeStep Step { get; private set; }

        public string Heading { get; private set; } = "Reply";

        public string Newsgroups { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;

        public string Body { get; set; } = string.Empty;

        public Guid? IdentityId { get; set; }

        public Guid? ServerId { get; set; }

        public IReadOnlyList<IdentityDto> Identities { get; private set; } = [];

        public IReadOnlyList<ServerDto> PostingServers { get; private set; } = [];

        public PostPreviewDto? Preview { get; private set; }

        public string Status { get; private set; } = string.Empty;

        public string Error { get; private set; } = string.Empty;

        public bool Busy { get; private set; }

        public string LastResult { get; private set; } = string.Empty;

        public Task StartReplyAsync(Guid articleId) {
            return StartAsync("Reply", ct => _backend.ReplyAsync(articleId, ct));
        }

        public Task StartNewAsync(Guid groupId) {
            return StartAsync("New post", ct => _backend.NewPostAsync(groupId, ct));
        }

        /// <summary>Called by the page after every edit. Saves the draft shortly after typing stops.</summary>
        public void Edited() {
            _pending?.Cancel();
            _pending = new CancellationTokenSource();
            var token = _pending.Token;
            Status = "Editing…";
            _ = SaveSoonAsync(token);
        }

        public async Task<bool> ShowPreviewAsync() {
            return await GuardAsync(async () => {
                await SaveNowAsync();
                Preview = await _backend.PreviewAsync(_draft!.Id, CancellationToken.None);
                Step = ComposeStep.Previewing;
            });
        }

        public void BackToEditing() {
            Step = ComposeStep.Editing;
            Notify();
        }

        /// <summary>Sends the draft. Returns true when it went out; on failure the draft is kept and the reason is shown.</summary>
        public async Task<bool> SendAsync() {
            var sent = false;
            await GuardAsync(async () => {
                var result = await _backend.SendAsync(_draft!.Id, Preview?.ServerId, CancellationToken.None);
                LastResult = result.AlreadyThere ? $"It had already arrived on {result.ServerName}, so nothing was sent twice." : $"Posted through {result.ServerName}.";
                Step = ComposeStep.Closed;
                sent = true;
            });
            return sent;
        }

        public async Task<bool> SaveIdentityAsync(string name, string email) {
            if (name.Trim().Length == 0 || !email.Contains('@', StringComparison.Ordinal)) {
                Error = "Enter a name and an email address (it needs an @).";
                Notify();
                return false;
            }

            return await GuardAsync(async () => {
                var identity = await _backend.CreateIdentityAsync(new IdentityInput(name.Trim(), name.Trim(), email.Trim(), string.Empty, true), CancellationToken.None);
                Identities = [identity];
                await OpenDraftAsync();
            });
        }

        /// <summary>Closes the editor. The draft is kept unless nothing was written.</summary>
        public async Task CloseAsync() {
            _pending?.Cancel();
            if (_draft is not null) {
                if (Subject.Trim().Length == 0 && Body.Trim().Length == 0) {
                    await _backend.DeleteDraftAsync(_draft.Id, CancellationToken.None);
                } else if (Step is ComposeStep.Editing or ComposeStep.Previewing) {
                    await SaveNowAsync();
                }
            }

            Step = ComposeStep.Closed;
            _draft = null;
            Notify();
        }

        private async Task StartAsync(string heading, Func<CancellationToken, Task<DraftDto>> create) {
            Error = string.Empty;
            await GuardAsync(async () => {
                Identities = await _backend.ListIdentitiesAsync(CancellationToken.None);
                PostingServers = (await _backend.ListServersAsync(CancellationToken.None)).Where(s => s.CanPost).ToList();
                Heading = heading;
                _create = create;
                if (Identities.Count == 0) {
                    Step = ComposeStep.NeedsIdentity;
                    return;
                }

                await OpenDraftAsync();
            });
        }

        private async Task OpenDraftAsync() {
            _draft = await _create!(CancellationToken.None);
            (Newsgroups, Subject, Body) = (_draft.Newsgroups, _draft.Subject, _draft.Body);
            IdentityId = _draft.IdentityId ?? Identities.FirstOrDefault(i => i.IsDefault)?.Id ?? Identities[0].Id;
            ServerId = _draft.ServerId;
            Preview = null;
            Status = string.Empty;
            Step = ComposeStep.Editing;
        }

        private async Task SaveSoonAsync(CancellationToken token) {
            try {
                await Task.Delay(AutosaveDelay, token);
                await SaveNowAsync();
                Status = "Draft saved a moment ago";
            } catch (OperationCanceledException) {
                return;
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                Status = "Could not save the draft: " + failure.Message;
            }

            Notify();
        }

        private async Task SaveNowAsync() {
            if (_draft is not null) {
                _draft = await _backend.SaveDraftAsync(_draft.Id, new DraftInput(Newsgroups, Subject, Body, IdentityId, ServerId), CancellationToken.None);
            }
        }

        private async Task<bool> GuardAsync(Func<Task> action) {
            Busy = true;
            Error = string.Empty;
            Notify();
            try {
                await action();
                return true;
            } catch (Exception ex) when (FailureReader.From(ex) is { } failure) {
                Error = failure.Message;
                return false;
            } finally {
                Busy = false;
                Notify();
            }
        }
    }
}
