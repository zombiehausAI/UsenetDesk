using Microsoft.EntityFrameworkCore;
using UsenetDesk.Core.Api;
using UsenetDesk.Core.Posting;
using UsenetDesk.Data;

namespace UsenetDesk.Daemon.Posting {
    public sealed class IdentityService {
        private readonly IDbContextFactory<UsenetDeskDbContext> _factory;

        public IdentityService(IDbContextFactory<UsenetDeskDbContext> factory) {
            _factory = factory;
        }

        public async Task<IReadOnlyList<IdentityDto>> ListAsync(CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var identities = await db.Identities.AsNoTracking().OrderByDescending(identity => identity.IsDefault).ThenBy(identity => identity.Label).ToListAsync(cancellationToken);
            return identities.Select(ToDto).ToList();
        }

        public async Task<IdentityDto> CreateAsync(IdentityInput input, CancellationToken cancellationToken) {
            Validate(input);
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var identity = new Identity();
            Apply(input, identity);
            identity.IsDefault = input.IsDefault || !await db.Identities.AnyAsync(cancellationToken);
            db.Identities.Add(identity);
            await ClearOtherDefaultsAsync(db, identity, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return ToDto(identity);
        }

        public async Task<IdentityDto> UpdateAsync(Guid id, IdentityInput input, CancellationToken cancellationToken) {
            Validate(input);
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var identity = await db.Identities.FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken)
                ?? throw new KeyNotFoundException("That identity no longer exists.");
            Apply(input, identity);
            identity.IsDefault = input.IsDefault || identity.IsDefault;
            await ClearOtherDefaultsAsync(db, identity, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return ToDto(identity);
        }

        public async Task DeleteAsync(Guid id, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            var wasDefault = await db.Identities.Where(identity => identity.Id == id).Select(identity => identity.IsDefault).FirstOrDefaultAsync(cancellationToken);
            await db.Identities.Where(identity => identity.Id == id).ExecuteDeleteAsync(cancellationToken);
            if (wasDefault) {
                var next = await db.Identities.OrderBy(identity => identity.Label).FirstOrDefaultAsync(cancellationToken);
                if (next is not null) {
                    next.IsDefault = true;
                    await db.SaveChangesAsync(cancellationToken);
                }
            }
        }

        /// <summary>The identity for a draft: its own choice, else the default, else any.</summary>
        public async Task<Identity?> ResolveAsync(Guid? identityId, CancellationToken cancellationToken) {
            await using var db = await _factory.CreateDbContextAsync(cancellationToken);
            if (identityId is Guid chosen) {
                var found = await db.Identities.AsNoTracking().FirstOrDefaultAsync(identity => identity.Id == chosen, cancellationToken);
                if (found is not null) {
                    return found;
                }
            }

            return await db.Identities.AsNoTracking().OrderByDescending(identity => identity.IsDefault).FirstOrDefaultAsync(cancellationToken);
        }

        private static void Validate(IdentityInput input) {
            if (string.IsNullOrWhiteSpace(input.Label)) {
                throw new ArgumentException("Give this identity a label, for example \"Personal\".");
            }

            if (string.IsNullOrWhiteSpace(input.DisplayName)) {
                throw new ArgumentException("Enter the name that should appear on your posts.");
            }

            var email = input.Email.Trim();
            var at = email.IndexOf('@', StringComparison.Ordinal);
            if (at < 1 || at == email.Length - 1 || email.Any(char.IsWhiteSpace)) {
                throw new ArgumentException("Enter an email address like name@example.com. Tip: use an address you do not mind being public, or one ending in .invalid.");
            }
        }

        private static void Apply(IdentityInput input, Identity identity) {
            identity.Label = input.Label.Trim();
            identity.DisplayName = input.DisplayName.Trim();
            identity.Email = input.Email.Trim();
            identity.Signature = input.Signature.TrimEnd();
        }

        private static async Task ClearOtherDefaultsAsync(UsenetDeskDbContext db, Identity chosen, CancellationToken cancellationToken) {
            if (!chosen.IsDefault) {
                return;
            }

            foreach (var other in await db.Identities.Where(identity => identity.Id != chosen.Id && identity.IsDefault).ToListAsync(cancellationToken)) {
                other.IsDefault = false;
            }
        }

        private static IdentityDto ToDto(Identity identity) {
            return new IdentityDto(identity.Id, identity.Label, identity.DisplayName, identity.Email, identity.Signature, identity.IsDefault);
        }
    }
}
