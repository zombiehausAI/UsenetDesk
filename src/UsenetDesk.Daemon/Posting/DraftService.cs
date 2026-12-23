using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Posting;
using UsenetDesk.Data;

namespace UsenetDesk.Daemon.Posting {
    public sealed class DraftService {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;
        private readonly TimeProvider _time;

        public DraftService(IDbContextFactory<UsenetDeskDbContext> factory, TimeProvider time) {
            _factory = factory;
            _time = time;
        }

        public async Task<IReadOnlyList<DraftDto>> ListAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var drafts = await db.Drafts.AsNoTracking().OrderByDescending(draft => draft.UpdatedAt).ToListAsync(cancellationToken);
            return drafts.Select(ToDto).ToList();
        }

        public async Task<DraftDto> GetAsync(Guid id, CancellationToken cancellationToken) {
            return ToDto(await LoadAsync(id, cancellationToken));
        }

        public async Task<Draft> LoadAsync(Guid id, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            return await db.Drafts.AsNoTracking().FirstOrDefaultAsync(draft => draft.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That draft no longer exists.");
        }

        public async Task<DraftDto> AddAsync(Draft draft, CancellationToken cancellationToken) {
            draft.UpdatedAt = _time.GetUtcNow();
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            db.Drafts.Add(draft);
            await db.SaveChangesAsync(cancellationToken);
            return ToDto(draft);
        }

        /// <summary>Autosave: stores what the user typed. The Message-ID, kind and references never change.</summary>
        public async Task<DraftDto> SaveAsync(Guid id, DraftInput input, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var draft = await db.Drafts.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That draft no longer exists.");
            draft.Newsgroups = input.Newsgroups;
            draft.Subject = input.Subject;
            draft.Body = input.Body;
            draft.IdentityId = input.IdentityId;
            draft.ServerId = input.ServerId;
            draft.UpdatedAt = _time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
            return ToDto(draft);
        }

        public async Task RecordFailureAsync(Guid id, string reason, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Drafts.Where(draft => draft.Id == id).ExecuteUpdateAsync(setters => setters.SetProperty(draft => draft.LastError, reason), cancellationToken);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            await db.Drafts.Where(draft => draft.Id == id).ExecuteDeleteAsync(cancellationToken);
        }

        public static DraftDto ToDto(Draft draft) {
            return new DraftDto(draft.Id, draft.Kind, draft.Newsgroups, draft.Subject, draft.References, draft.Body, draft.IdentityId, draft.ServerId, draft.MessageId, draft.LastError, draft.UpdatedAt);
        }
    }
}
