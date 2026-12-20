using System.ComponentModel.DataAnnotations;

using Docentric.EInvoice.Validator.RestServer.Configuration;

using Microsoft.Extensions.Options;

using DataAnnotationsValidator = System.ComponentModel.DataAnnotations.Validator;

namespace Docentric.EInvoice.Validator.RestServer.Tests.Configuration;

/// <summary>
/// Tests the validation of <see cref="MustangCliOptions"/>.
/// </summary>
public class MustangCliOptionsTests
{
    private static bool IsValid(string javaMaxHeapSize)
    {
        MustangCliOptions options = new() { JavaMaxHeapSize = javaMaxHeapSize };
        return DataAnnotationsValidator.TryValidateObject(options, new ValidationContext(options), [], validateAllProperties: true);
    }

    /// <summary>
    /// Verifies that the default options are valid.
    /// </summary>
    [Fact]
    public void WhenOptionsHaveDefaultValuesThenOptionsAreValid()
    {
        Assert.True(IsValid(new MustangCliOptions().JavaMaxHeapSize));
    }

    /// <summary>
    /// Verifies that Java heap sizes with and without a unit are accepted.
    /// </summary>
    /// <param name="javaMaxHeapSize">The configured maximum heap size.</param>
    [Theory]
    [InlineData("1G")]
    [InlineData("2g")]
    [InlineData("512m")]
    [InlineData("4096M")]
    [InlineData("1048576k")]
    [InlineData("2147483648")]
    public void WhenJavaMaxHeapSizeIsJavaHeapSizeThenOptionsAreValid(string javaMaxHeapSize)
    {
        Assert.True(IsValid(javaMaxHeapSize));
    }

    /// <summary>
    /// Verifies that values that are not a Java heap size are rejected, including values that add other Java options.
    /// </summary>
    /// <param name="javaMaxHeapSize">The configured maximum heap size.</param>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("0")]
    [InlineData("01G")]
    [InlineData("1.5G")]
    [InlineData("1T")]
    [InlineData("1GB")]
    [InlineData("-1G")]
    [InlineData("-Xmx1G")]
    [InlineData(" 1G")]
    [InlineData("1G ")]
    [InlineData("1G\n")]
    [InlineData("1G -XX:+UseG1GC")]
    [InlineData("abc")]
    public void WhenJavaMaxHeapSizeIsNotJavaHeapSizeThenOptionsAreInvalid(string javaMaxHeapSize)
    {
        Assert.False(IsValid(javaMaxHeapSize));
    }

    /// <summary>
    /// Verifies that the server does not start when the configured maximum heap size is not valid.
    /// </summary>
    [Fact]
    public void WhenConfiguredJavaMaxHeapSizeIsInvalidThenServerDoesNotStart()
    {
        using InvalidJavaMaxHeapSizeRestServerFactory factory = new();

        Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
    }
}
