using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

public sealed class PreviewHeaderCultureTests : BunitContext
{
    public PreviewHeaderCultureTests()
    {
        Services.AddKlyrooDisplay();
        JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void The_size_in_the_header_follows_the_culture_of_the_page_like_the_file_list()
    {
        var cut = Render<CascadingValue<KlyLocale>>(p => p
            .Add(x => x.Value, KlyLocales.Fr)
            .AddChildContent<KlyFilePreviewProvider>());
        Services.GetRequiredService<FilePreviewService>().Open(new FilePreviewFile { Src = "/files/photo.png", Size = 2560 });
        cut.FindComponent<KlyFilePreviewProvider>().Render();

        var meta = cut.Find("[data-slot=file-preview-meta]").TextContent;
        Assert.Contains("2,5 KB", meta, StringComparison.Ordinal);
    }
}
