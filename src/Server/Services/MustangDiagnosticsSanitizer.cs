using System.Text;
using System.Text.RegularExpressions;

namespace Docentric.EInvoice.Validator.RestServer.Services;

/// <summary>
/// Removes server details from Mustang CLI diagnostics before the API returns them to a client.
/// </summary>
/// <remarks>
/// The diagnostics keep the messages that help the client to correct the input. Java stack frames and
/// absolute file system paths (temporary files, install directory, user profile) are removed.
/// </remarks>
public static partial class MustangDiagnosticsSanitizer
{
    /// <summary>
    /// The text that replaces an absolute file system path.
    /// </summary>
    public const string PathPlaceholder = "<file>";

    // The characters after a path prefix that still belong to the path.
    private const string PathTailPattern = @"[^\s""'<>|)\],;]*";

    // The characters of a quoted path. A quoted path can contain spaces, and a double-quoted path can contain an
    // apostrophe, so the path ends only at the quote that opened it. A single-quoted path with an apostrophe is
    // ambiguous, and the replacement stops at the apostrophe.
    private const string QuotedPathTailPattern = @"(?:(?!\k<quote>)[^\r\n<>|])*";

    private const string QuotedPathReplacement = "${quote}" + PathPlaceholder + "${quote}";

    // Known directories can contain spaces, so they are replaced before the generic path patterns.
    private static readonly Regex KnownDirectoriesRegex = CreateKnownDirectoriesRegex(
        Path.GetTempPath(),
        AppContext.BaseDirectory,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

    /// <summary>
    /// Removes Java stack frames and absolute file system paths from Mustang CLI diagnostics.
    /// </summary>
    /// <param name="diagnostics">The diagnostics, usually the standard error output of the Mustang CLI.</param>
    /// <returns>
    /// The sanitized diagnostics with lines separated by <c>\n</c>, or <see langword="null"/> when
    /// <paramref name="diagnostics"/> is empty or contains only removed lines.
    /// </returns>
    public static string? Sanitize(string? diagnostics)
    {
        if (string.IsNullOrWhiteSpace(diagnostics))
            return null;

        StringBuilder builder = new();
        foreach (string rawLine in diagnostics.Split('\n'))
        {
            string line = rawLine.TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line) || StackFrameRegex().IsMatch(line))
                continue;

            line = ReplaceFilePaths(line, includeUnixPaths: true);

            if (builder.Length > 0)
                builder.Append('\n');
            builder.Append(line);
        }

        return builder.Length == 0 ? null : builder.ToString();
    }

    /// <summary>
    /// Replaces absolute file system paths and file URLs in a text with <see cref="PathPlaceholder"/>.
    /// </summary>
    /// <param name="text">The text to sanitize.</param>
    /// <param name="includeUnixPaths">
    /// <see langword="true"/> to also replace absolute Unix paths outside the known directories. Use
    /// <see langword="false"/> for validation reports, because their XPath locations look like Unix paths.
    /// </param>
    /// <returns>The text without absolute file system paths.</returns>
    internal static string ReplaceFilePaths(string text, bool includeUnixPaths)
    {
        // A quoted path can contain spaces, so the complete quoted path is replaced first.
        // A generic pattern stops at the first space and would leave the rest of the path in the text.
        // A quoted file URL cannot be an XPath location, so it is also replaced in validation reports.
        string result = QuotedFileUrlRegex().Replace(text, QuotedPathReplacement);
        result = QuotedWindowsPathRegex().Replace(result, QuotedPathReplacement);
        if (includeUnixPaths)
            result = QuotedUnixPathRegex().Replace(result, QuotedPathReplacement);

        result = KnownDirectoriesRegex.Replace(result, PathPlaceholder);
        result = FileUrlRegex().Replace(result, PathPlaceholder);
        result = WindowsPathRegex().Replace(result, PathPlaceholder);
        if (includeUnixPaths)
            result = UnixPathRegex().Replace(result, PathPlaceholder);

        return result;
    }

    private static Regex CreateKnownDirectoriesRegex(params string[] directories)
    {
        // Java writes file URLs with "/" also on Windows, so each separator matches both "\" and "/".
        IEnumerable<string> patterns = directories
            .Select(directory => directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            .Where(directory => directory.Length > 1)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(directory => directory.Length)
            .Select(directory => string.Join(@"[\\/]", directory.Split('\\', '/').Select(Regex.Escape))
                + @"(?![\w.-])" + PathTailPattern);

        RegexOptions options = RegexOptions.CultureInvariant;
        if (OperatingSystem.IsWindows())
            options |= RegexOptions.IgnoreCase;

        // "(?!)" never matches. It is used when no known directory is available.
        return new Regex(string.Join('|', patterns.DefaultIfEmpty("(?!)")), options);
    }

    // Java stack frames ("\tat org.example.Type.method(Type.java:10)") and the "... 12 more" summary lines.
    [GeneratedRegex(@"^\s+(at\s|\.\.\.\s\d+\smore\s*$)", RegexOptions.CultureInvariant)]
    private static partial Regex StackFrameRegex();

    // Drive paths ("C:\Users\..." or "C:/Users/...") and UNC paths ("\\server\share\...").
    [GeneratedRegex(@"((?<![\w])[A-Za-z]:[\\/]|\\\\[^\s\\]+\\)" + PathTailPattern, RegexOptions.CultureInvariant)]
    private static partial Regex WindowsPathRegex();

    // Quoted drive paths and UNC paths, for example "C:\Program Files\Java\conf\security\java.security".
    [GeneratedRegex(@"(?<quote>[""'])((?<![\w])[A-Za-z]:[\\/]|\\\\[^\s\\""']+\\)" + QuotedPathTailPattern + @"\k<quote>", RegexOptions.CultureInvariant)]
    private static partial Regex QuotedWindowsPathRegex();

    // Quoted file URLs, also inside JAR URLs, for example "file:/C:/Program Files/Java/conf/security/java.security"
    // or "jar:file:/C:/My App/Mustang-CLI.jar!/xslt/a.xslt". A slash must follow "file:", so that text such as
    // 'file: "in.xml"' does not change.
    [GeneratedRegex(@"(?<quote>[""'])(jar:)?file:/" + QuotedPathTailPattern + @"\k<quote>", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex QuotedFileUrlRegex();

    // Quoted absolute Unix paths, for example "/usr/lib/jvm/java 21/conf/security/java.security".
    [GeneratedRegex(@"(?<quote>[""'])/(?!/)" + QuotedPathTailPattern + @"\k<quote>", RegexOptions.CultureInvariant)]
    private static partial Regex QuotedUnixPathRegex();

    // File URLs, also inside JAR URLs ("jar:file:/C:/app/Mustang-CLI.jar!/xslt/..."). A known directory in the URL
    // is already replaced, so the placeholder after "file:/" or "file:" is part of the match. A slash or the
    // placeholder must follow "file:", so that text such as "Cannot read file: in.xml" does not change.
    [GeneratedRegex(@"(?<![\w])(jar:)?file:(/+(" + PathPlaceholder + ")?|" + PathPlaceholder + ")" + PathTailPattern, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex FileUrlRegex();

    // Absolute Unix paths at the start of a token. A path after "//" is not changed, so URLs stay readable.
    [GeneratedRegex(@"(?<=^|[\s""'=(\[,:])/(?!/)[^\s""'<>|)\],;]+", RegexOptions.CultureInvariant)]
    private static partial Regex UnixPathRegex();
}
