using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

// The header of the preview names the kind of the file in the language of the page, not with the name of the enum value.
public sealed class PreviewKindLabelTests : BunitContext
{
    public PreviewKindLabelTests()
    {
        Services.AddKlyrooDisplay();
        JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData("en", "/files/report.pdf", "PDF")]
    [InlineData("en", "/files/data.csv", "CSV")]
    [InlineData("fr", "/files/clip.mp4", "Vidéo")]
    [InlineData("fr", "/files/notes.txt", "Texte")]
    [InlineData("de", "/files/photo.png", "Bild")]
    public void The_header_names_the_kind_in_the_locale(string locale, string src, string expected)
    {
        var cut = Render<CascadingValue<KlyLocale>>(p => p
            .Add(x => x.Value, KlyLocales.All.Single(l => l.Code == locale))
            .AddChildContent<KlyFilePreviewProvider>());
        Services.GetRequiredService<FilePreviewService>().Open(new FilePreviewFile { Src = src });
        cut.FindComponent<KlyFilePreviewProvider>().Render();

        Assert.Equal(expected, cut.Find("[data-slot=file-preview-meta] span").TextContent.Trim());
    }
}
