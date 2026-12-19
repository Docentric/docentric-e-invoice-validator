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

            line = KnownDirectoriesRegex.Replace(line, PathPlaceholder);
            line = WindowsPathRegex().Replace(line, PathPlaceholder);
            line = UnixPathRegex().Replace(line, PathPlaceholder);

            if (builder.Length > 0)
                builder.Append('\n');
            builder.Append(line);
        }

        return builder.Length == 0 ? null : builder.ToString();
    }

    private static Regex CreateKnownDirectoriesRegex(params string[] directories)
    {
        IEnumerable<string> patterns = directories
            .Select(directory => directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            .Where(directory => directory.Length > 1)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(directory => directory.Length)
            .Select(directory => Regex.Escape(directory) + PathTailPattern);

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

    // Absolute Unix paths at the start of a token. A path after "//" is not changed, so URLs stay readable.
    [GeneratedRegex(@"(?<=^|[\s""'=(\[,:])/(?!/)[^\s""'<>|)\],;]+", RegexOptions.CultureInvariant)]
    private static partial Regex UnixPathRegex();
}
