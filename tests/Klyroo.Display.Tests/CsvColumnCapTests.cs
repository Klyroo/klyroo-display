using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

// The CSV preview keeps its first 1,000 rows; a wide file is also cut to its first 50 columns, with a notice, so a file of
// thousands of columns does not draw millions of cells.
public sealed class CsvColumnCapTests : BunitContext
{
    public CsvColumnCapTests()
    {
        Services.AddKlyrooDisplay();
        JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<KlyFilePreviewProvider> Preview(int columns)
    {
        var header = string.Join(',', Enumerable.Range(1, columns).Select(c => $"C{c}"));
        var row = string.Join(',', Enumerable.Range(1, columns));
        var provider = Render<KlyFilePreviewProvider>();
        Services.GetRequiredService<FilePreviewService>().Open(new FilePreviewFile { Src = "/files/wide.csv", Name = "wide.csv", Content = $"{header}\n{row}\n{row}" });
        provider.Render();
        return provider;
    }

    [Fact]
    public void A_wide_file_shows_its_first_50_columns_and_says_so()
    {
        var cut = Preview(120);

        // The row number column, then 50 columns.
        Assert.Equal(51, cut.FindAll("[data-slot=renderer-csv] thead th").Count);
        Assert.All(cut.FindAll("[data-slot=csv-row]"), r => Assert.Equal(51, r.QuerySelectorAll("td").Length));
        Assert.Equal("Showing first 50 of 120 columns", cut.Find("[data-slot=csv-columns-truncated]").TextContent.Trim());
        Assert.Contains("120 columns", cut.Find("[data-slot=csv-footer]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_file_of_50_columns_is_shown_whole()
    {
        var cut = Preview(50);

        Assert.Equal(51, cut.FindAll("[data-slot=renderer-csv] thead th").Count);
        Assert.Empty(cut.FindAll("[data-slot=csv-columns-truncated]"));
    }
}
