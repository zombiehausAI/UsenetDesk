namespace UsenetDesk.Core.Api {
    public sealed record IdentityInput(string Label, string DisplayName, string Email, string Signature, bool IsDefault);
}
