using System.Globalization;
using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

// The units of a file size follow the language: octets in French (o, Ko, Mo), the Cyrillic units in Russian.
public sealed class FileSizeUnitTests : BunitContext
{
    private static readonly string[] French = ["o", "Ko", "Mo", "Go", "To"];

    public FileSizeUnitTests()
    {
        Services.AddKlyrooDisplay();
        JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData(512, "512 o")]
    [InlineData(2_560, "2,5 Ko")]
    [InlineData(1_048_575, "1,0 Mo")]
    [InlineData(5_368_709_120, "5,0 Go")]
    [InlineData(2_199_023_255_552, "2,0 To")]
    public void The_units_are_the_ones_given(long bytes, string expected)
    {
        Assert.Equal(expected, FilePreviewService.FormatFileSize(bytes, CultureInfo.GetCultureInfo("fr-FR"), French));
    }

    [Fact]
    public void Five_units_are_needed()
    {
        Assert.Throws<ArgumentException>(() => FilePreviewService.FormatFileSize(1, null, ["B", "KB"]));
    }

    [Theory]
    [InlineData("en", "2.0 KB")]
    [InlineData("fr", "2,0 Ko")]
    [InlineData("ru", "2,0 КБ")]
    [InlineData("de", "2,0 KB")]
    public void The_file_list_writes_the_units_of_its_locale(string locale, string expected)
    {
        var cut = Render<CascadingValue<KlyLocale>>(p => p
            .Add(x => x.Value, KlyLocales.All.Single(l => l.Code == locale))
            .AddChildContent<KlyFileList>(l => l.Add(x => x.Files, [new FilePreviewFile { Src = "/a.csv", Size = 2_048 }])));

        Assert.Equal(expected, cut.Find("[data-slot=file-description]").TextContent);
    }
}
