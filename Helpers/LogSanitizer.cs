namespace BitAi.Insurance.Web.Helpers
{
    /// <summary>
    /// Sanitizes user-provided strings before they are written to log output
    /// to prevent log injection / log forging attacks.
    /// </summary>
    public static class LogSanitizer
    {
        /// <summary>
        /// Removes or replaces characters that could be used to forge log entries
        /// (newlines, carriage returns, tabs) with a safe placeholder.
        /// </summary>
        public static string Sanitize(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value
                .Replace("\r\n", " ")
                .Replace("\n", " ")
                .Replace("\r", " ")
                .Replace("\t", " ");
        }
    }
}
