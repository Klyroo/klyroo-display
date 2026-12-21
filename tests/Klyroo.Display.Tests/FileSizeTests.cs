using System.Globalization;
using Xunit;

namespace Klyroo.Display.Tests;

public sealed class FileSizeTests
{
    [Theory]
    [InlineData(1023, "1023 B")]
    [InlineData(2560, "2.5 KB")]
    [InlineData(10_199, "10 KB")]
    [InlineData(10_752, "11 KB")]
    [InlineData(1_048_064, "1.0 MB")]
    [InlineData(1_048_575, "1.0 MB")]
    [InlineData(1_572_864, "1.5 MB")]
    [InlineData(1_073_741_823, "1.0 GB")]
    [InlineData(2L * 1024 * 1024 * 1024, "2.0 GB")]
    [InlineData(1024L * 1024 * 1024 * 1024, "1.0 TB")]
    public void The_unit_is_chosen_after_rounding(long bytes, string expected)
    {
        Assert.Equal(expected, FilePreviewService.FormatFileSize(bytes, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void The_decimal_separator_follows_the_culture()
    {
        Assert.Equal("2,5 KB", FilePreviewService.FormatFileSize(2560, CultureInfo.GetCultureInfo("fr-FR")));
    }
}
