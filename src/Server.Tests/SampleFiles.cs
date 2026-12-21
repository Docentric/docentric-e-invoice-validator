namespace Docentric.EInvoice.Validator.RestServer.Tests;

internal static class SampleFiles
{
    /// <summary>
    /// Path to a valid Factur-X XML invoice copied next to the test binaries.
    /// </summary>
    public static string FacturXXmlPath { get; } = GetPath("factur-x e-invoice.xml");

    /// <summary>
    /// Path to a valid ZUGFeRD PDF invoice copied next to the test binaries.
    /// </summary>
    public static string ZugferdPdfPath { get; } = GetPath("ZuGFeRD e-Invoice.pdf");

    /// <summary>
    /// Path to a ZUGFeRD PDF invoice with a valid PDF part, for which the XML validation of Mustang CLI stops
    /// with exception type 22.
    /// </summary>
    /// <remarks>
    /// The embedded XML is <c>samples/factur-x e-invoice.xml</c> without the
    /// <c>ram:GuidelineSpecifiedDocumentContextParameter</c> element. To make the file again (for example after a
    /// Mustang CLI upgrade), remove that element from a copy of the XML and run this command with standard input
    /// redirected from an empty file:
    /// <code>
    /// java -Duser.name=server-tests -jar Mustang-CLI-2.27.0.jar --no-notices --disable-file-logging --action combine
    ///   --source "samples/ZuGFeRD e-Invoice.pdf" --source-xml &lt;changed XML&gt; --out &lt;this file&gt;
    ///   --format fx --version 2 --profile E --no-additional-attachments -i
    /// </code>
    /// Mustang CLI writes the user name of the computer into the PDF. The option <c>-Duser.name</c> prevents this.
    /// </remarks>
    public static string ZugferdPdfWithXmlValidationExceptionPath { get; } =
        Path.Combine(AppContext.BaseDirectory, "TestData", "ZuGFeRD e-Invoice with XML validation exception.pdf");

    private static string GetPath(string fileName) => Path.Combine(AppContext.BaseDirectory, "Samples", fileName);
}
