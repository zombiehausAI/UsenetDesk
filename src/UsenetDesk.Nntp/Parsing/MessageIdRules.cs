namespace UsenetDesk.Nntp.Parsing {
    public static class MessageIdRules {
        /// <summary>A Message-ID is "&lt;" and "&gt;" around a non-empty body with no spaces, controls or angle brackets inside, at most 250 bytes.</summary>
        public static bool IsValid(string? value) {
            if (string.IsNullOrEmpty(value) || value.Length < 3 || value.Length > 250 || value[0] != '<' || value[^1] != '>') {
                return false;
            }

            foreach (var c in value.AsSpan(1, value.Length - 2)) {
                if (c is <= ' ' or >= (char)127 or '<' or '>') {
                    return false;
                }
            }

            return true;
        }
    }
}
