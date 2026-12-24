namespace UsenetDesk.Downloads.Tools {
    /// <summary>What unpacking one archive achieved. Refused and Failed carry a reason written for the user.</summary>
    public sealed record ExtractionOutcome(string Archive, bool Success, string Message, IReadOnlyList<string> Files);
}
