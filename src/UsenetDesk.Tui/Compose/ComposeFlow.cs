using UsenetDesk.Core.Api;
using UsenetDesk.Tui.App;
using UsenetDesk.Tui.Views;

namespace UsenetDesk.Tui.Compose {
    /// <summary>Write in the user's editor, save the draft, show the preview. Sending is a separate, explicit step in the preview.</summary>
    public static class ComposeFlow {
        public static async Task StartAsync(ITuiHost host, Func<CancellationToken, Task<DraftDto>> createDraft) {
            var identities = await host.Backend.ListIdentitiesAsync(CancellationToken.None);
            if (identities.Count == 0) {
                host.Push(SetupForms.Identity());
                host.ShowInfo("Posting needs a name first. Fill this in, then try again.");
                return;
            }

            DraftDto? draft = null;
            if (await host.RunAsync("Preparing…", async ct => draft = await createDraft(ct)) && draft is not null) {
                await EditAsync(host, draft);
            }
        }

        public static async Task EditAsync(ITuiHost host, DraftDto draft) {
            var original = DraftFile.Format(draft);
            var folder = Path.Combine(host.CacheDirectory, "compose");
            var directory = Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var path = Path.Combine(directory.FullName, $"{draft.Id:N}.txt");
            await File.WriteAllTextAsync(path, original);
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            try {
                var started = true;
                await host.SuspendAsync(async () => started = await host.Tools.EditAsync(path, CancellationToken.None));
                if (!started) {
                    host.ShowError("No editor could be started. Set the EDITOR environment variable, for example EDITOR=nano.");
                    return;
                }

                var edited = await File.ReadAllTextAsync(path);
                if (edited == original) {
                    await host.RunAsync("Discarding…", ct => host.Backend.DeleteDraftAsync(draft.Id, ct));
                    host.ShowInfo("Nothing was written, so nothing was saved.");
                    return;
                }

                await PreviewAsync(host, draft, DraftFile.Parse(edited));
            } finally {
                File.Delete(path);
            }
        }

        private static async Task PreviewAsync(ITuiHost host, DraftDto draft, DraftParts parts) {
            PostPreviewDto? preview = null;
            var saved = await host.RunAsync("Checking…", async ct => {
                await host.Backend.SaveDraftAsync(draft.Id, new DraftInput(parts.Newsgroups, parts.Subject, parts.Body, draft.IdentityId, draft.ServerId), ct);
                preview = await host.Backend.PreviewAsync(draft.Id, ct);
            });
            if (saved && preview is not null) {
                host.Push(new PostPreviewView(draft, preview));
            }
        }
    }
}
