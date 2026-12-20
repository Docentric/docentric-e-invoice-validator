using Docentric.EInvoice.Validator.RestServer.Services;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Services;

/// <summary>
/// Tests the removal of server details from Mustang CLI diagnostics.
/// </summary>
public class MustangDiagnosticsSanitizerTests
{
    /// <summary>
    /// Verifies that empty diagnostics give no result.
    /// </summary>
    /// <param name="diagnostics">The empty diagnostics.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \r\n\t")]
    public void WhenDiagnosticsAreEmptyThenResultIsNull(string? diagnostics)
    {
        string? sanitized = MustangDiagnosticsSanitizer.Sanitize(diagnostics);

        Assert.Null(sanitized);
    }

    /// <summary>
    /// Verifies that diagnostics with only Java stack frames give no result.
    /// </summary>
    [Fact]
    public void WhenDiagnosticsContainOnlyStackFramesThenResultIsNull()
    {
        string? sanitized = MustangDiagnosticsSanitizer.Sanitize("\tat org.mustangproject.Main.main(Main.java:10)\n\t... 3 more\n");

        Assert.Null(sanitized);
    }

    /// <summary>
    /// Verifies that Java stack frames are removed and the exception messages are kept.
    /// </summary>
    [Fact]
    public void WhenDiagnosticsContainStackTraceThenOnlyMessagesAreKept()
    {
        const string diagnostics =
            "java.lang.IllegalStateException: Unsupported root element\r\n" +
            "\tat org.mustangproject.validator.XMLValidator.validate(XMLValidator.java:120)\r\n" +
            "    at org.mustangproject.commandline.Main.main(Main.java:50)\r\n" +
            "Caused by: java.io.IOException: Stream closed\r\n" +
            "\t... 12 more\r\n";

        string? sanitized = MustangDiagnosticsSanitizer.Sanitize(diagnostics);

        Assert.Equal("java.lang.IllegalStateException: Unsupported root element\nCaused by: java.io.IOException: Stream closed", sanitized);
    }

    /// <summary>
    /// Verifies that absolute file system paths are replaced with a placeholder.
    /// </summary>
    /// <param name="diagnostics">The diagnostics with a path.</param>
    /// <param name="expected">The expected sanitized diagnostics.</param>
    [Theory]
    [InlineData(@"Source PDF set to C:\Users\jane\AppData\Local\Temp\tmp1A.pdf", "Source PDF set to <file>")]
    [InlineData(@"Source PDF set to D:/data/in.pdf", "Source PDF set to <file>")]
    [InlineData(@"Cannot read \\fileserver\share\invoice.xml", "Cannot read <file>")]
    [InlineData("java.io.FileNotFoundException: /tmp/tmp1A.xml (No such file or directory)", "java.io.FileNotFoundException: <file> (No such file or directory)")]
    [InlineData("Source file '/home/app/in.xml' is empty", "Source file '<file>' is empty")]
    [InlineData("[URL=jar:file:/C:/app/Mustang-CLI-2.27.0.jar!/xslt/a.xslt]", "[URL=<file>]")]
    [InlineData("[URL=jar:file:/app/Mustang-CLI-2.27.0.jar!/xslt/a.xslt]", "[URL=<file>]")]
    [InlineData(@"Cannot read ""C:\Program Files\Java\conf\security\java.security"" now", "Cannot read \"<file>\" now")]
    [InlineData(@"Cannot read 'D:\My Invoices\in.pdf' now", "Cannot read '<file>' now")]
    [InlineData("Cannot read \"/usr/lib/jvm/java 21/conf/security/java.security\" now", "Cannot read \"<file>\" now")]
    [InlineData("Loaded file:///opt/mustang/x.xslt now", "Loaded <file> now")]
    [InlineData(@"Cannot read ""D:\Invoice Archive\O'Brien\invoice.xml"" now", "Cannot read \"<file>\" now")]
    [InlineData("Cannot read \"/opt/O'Brien dir/a.xml\" now", "Cannot read \"<file>\" now")]
    [InlineData("Loaded \"file:/C:/Program Files/Java/conf/security/java.security\" now", "Loaded \"<file>\" now")]
    [InlineData("Loaded \"jar:file:/C:/My App/Mustang-CLI-2.27.0.jar!/xslt/a.xslt\" now", "Loaded \"<file>\" now")]
    [InlineData("Loaded 'file:/opt/my app/a.xml' now", "Loaded '<file>' now")]
    public void WhenDiagnosticsContainPathThenPathIsReplaced(string diagnostics, string expected)
    {
        string? sanitized = MustangDiagnosticsSanitizer.Sanitize(diagnostics);

        Assert.Equal(expected, sanitized);
    }

    /// <summary>
    /// Verifies that a file URL in the temporary directory of the server is fully replaced. Java writes file URLs
    /// with forward slashes also on Windows.
    /// </summary>
    [Fact]
    public void WhenDiagnosticsContainTemporaryFileUrlThenUrlIsReplaced()
    {
        string url = "file:/" + Path.Combine(Path.GetTempPath(), "tmp1A2B.tmp").Replace('\\', '/');

        string? sanitized = MustangDiagnosticsSanitizer.Sanitize($"Source XML set to {url}");

        Assert.Equal("Source XML set to <file>", sanitized);
    }

    /// <summary>
    /// Verifies that a file URL without a slash after "file:" is fully replaced when it contains the temporary
    /// directory of the server. The known directory is replaced first, so only the placeholder follows "file:".
    /// </summary>
    [Fact]
    public void WhenDiagnosticsContainTemporaryFileUrlWithoutSlashThenUrlIsReplaced()
    {
        string url = "file:" + Path.Combine(Path.GetTempPath(), "tmp1A2B.tmp").Replace('\\', '/');

        string? sanitized = MustangDiagnosticsSanitizer.Sanitize($"Source XML set to {url}");

        Assert.Equal("Source XML set to <file>", sanitized);
    }

    /// <summary>
    /// Verifies that a quoted file URL in the temporary directory of the server is fully replaced when the file name
    /// contains a space.
    /// </summary>
    [Fact]
    public void WhenDiagnosticsContainQuotedTemporaryFileUrlWithSpaceThenUrlIsReplaced()
    {
        string url = "file:/" + Path.Combine(Path.GetTempPath(), "tmp 1A2B.tmp").Replace('\\', '/');

        string? sanitized = MustangDiagnosticsSanitizer.Sanitize($"Source XML set to \"{url}\"");

        Assert.Equal("Source XML set to \"<file>\"", sanitized);
    }

    /// <summary>
    /// Verifies that a path in the temporary directory of the server is fully replaced.
    /// </summary>
    [Fact]
    public void WhenDiagnosticsContainTemporaryFileThenPathIsReplaced()
    {
        string path = Path.Combine(Path.GetTempPath(), "tmp1A2B.tmp");

        string? sanitized = MustangDiagnosticsSanitizer.Sanitize($"Source XML set to {path}");

        Assert.Equal("Source XML set to <file>", sanitized);
    }

    /// <summary>
    /// Verifies that text without paths, including URLs, relative names, dates and the word "file" followed by a
    /// colon, is not changed.
    /// </summary>
    /// <param name="diagnostics">The diagnostics without an absolute path.</param>
    [Theory]
    [InlineData("See https://www.mustangproject.org/commandline/ for details")]
    [InlineData("[ERROR] [BR-CO-15] Invoice total amount with VAT = Invoice total amount without VAT + Invoice total VAT amount.")]
    [InlineData("File in.xml is valid and/or complete on 2024/01/31")]
    [InlineData("Could not read file: invoice.xml")]
    [InlineData("Input file:invoice.xml")]
    [InlineData("Could not read file: \"in.xml\"")]
    public void WhenDiagnosticsContainNoPathThenTextIsNotChanged(string diagnostics)
    {
        string? sanitized = MustangDiagnosticsSanitizer.Sanitize(diagnostics);

        Assert.Equal(diagnostics, sanitized);
    }
}
