namespace UsenetDesk.Core.Api {
    public sealed record IdentityDto(Guid Id, string Label, string DisplayName, string Email, string Signature, bool IsDefault);
}
