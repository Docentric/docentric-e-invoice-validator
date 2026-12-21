using System.ComponentModel.DataAnnotations;

namespace Docentric.EInvoice.Validator.RestServer.Configuration;

/// <summary>
/// Settings for the Java process that runs the Mustang CLI.
/// </summary>
public sealed class MustangCliOptions
{
    /// <summary>
    /// The name of the configuration section that contains these settings.
    /// </summary>
    public const string SectionName = "MustangCli";

    /// <summary>
    /// The maximum heap size used when no value is configured.
    /// </summary>
    public const string DefaultJavaMaxHeapSize = "1G";

    /// <summary>
    /// Gets or sets the maximum heap size of the Java process, in the format of the Java option <c>-Xmx</c> without the
    /// option name, for example <c>512m</c>, <c>1G</c> or <c>4096M</c>. A value without a unit is in bytes.
    /// </summary>
    /// <remarks>
    /// The value can contain only digits and one unit letter, so this setting cannot add other options to the Java command line.
    /// </remarks>
    [Required(AllowEmptyStrings = false)]
    [RegularExpression("^[1-9][0-9]*[kKmMgG]?$", ErrorMessage = "MustangCli:JavaMaxHeapSize must be a Java heap size, for example 512m, 1G or 4096M.")]
    public string JavaMaxHeapSize { get; set; } = DefaultJavaMaxHeapSize;
}
