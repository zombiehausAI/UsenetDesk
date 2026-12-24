namespace UsenetDesk.UI.State {
    public static class Aria {
        /// <summary>Blazor writes a true bool as "True", which is not a valid ARIA value and does not match the CSS. This writes "true" or "false".</summary>
        public static string Flag(bool value) {
            return value ? "true" : "false";
        }
    }
}
