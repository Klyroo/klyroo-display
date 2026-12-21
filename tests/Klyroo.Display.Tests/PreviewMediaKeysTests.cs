using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

// The arrows, Home and End move the seek and volume sliders of a player: in a gallery they must not also go to another file.
public sealed class PreviewMediaKeysTests : BunitContext
{
    public PreviewMediaKeysTests()
    {
        Services.AddKlyrooDisplay();
        JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private (IRenderedComponent<KlyFilePreviewProvider> Provider, FilePreviewService Service) OpenGallery(params string[] sources)
    {
        var provider = Render<KlyFilePreviewProvider>();
        var service = Services.GetRequiredService<FilePreviewService>();
        service.OpenGallery(sources.Select(s => new FilePreviewFile { Src = s }).ToList());
        provider.Render();
        return (provider, service);
    }

    [Theory]
    [InlineData("/media/a.mp4", "ArrowRight")]
    [InlineData("/media/a.mp4", "End")]
    [InlineData("/media/a.mp3", "ArrowRight")]
    public void A_key_on_the_seek_slider_does_not_change_the_file(string source, string key)
    {
        var (provider, service) = OpenGallery(source, "/media/b.png");

        provider.Find("[data-slot=media-seek]").KeyDown(new KeyboardEventArgs { Key = key });

        Assert.Equal(0, service.CurrentIndex);
        Assert.True(service.IsOpen);
    }

    [Fact]
    public void Escape_on_a_player_control_still_closes_the_preview()
    {
        var (provider, service) = OpenGallery("/media/a.mp4", "/media/b.png");

        provider.Find("[data-slot=media-seek]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.False(service.IsOpen);
    }

    [Fact]
    public void The_arrows_still_change_the_file_from_the_dialog()
    {
        var (provider, service) = OpenGallery("/media/a.mp4", "/media/b.png");

        provider.Find("[data-slot=file-preview-provider]").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal(1, service.CurrentIndex);
    }
}
