using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

public sealed class SecurityAdversarialTests : BunitContext
{
    public SecurityAdversarialTests()
    {
        Services.AddKlyrooDisplay();
        var module = JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js");
        module.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JAVASCRIPT:alert(1)")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("data:image/svg+xml,<svg onload=alert(1)>")]
    [InlineData("//evil.example/payload.mp4")]
    public void Video_and_audio_players_refuse_dangerous_media_urls(string dangerousUrl)
    {
        var video = Render<KlyVideoPlayer>(p => p
            .Add(x => x.Src, dangerousUrl)
            .Add(x => x.Poster, dangerousUrl)
            .Add(x => x.Download, true)
            .Add(x => x.DownloadUrl, dangerousUrl));

        Assert.DoesNotContain("javascript:", video.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("vbscript:", video.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:text/html", video.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("//evil.example", video.Markup, StringComparison.OrdinalIgnoreCase);

        var audio = Render<KlyAudioPlayer>(p => p
            .Add(x => x.Src, dangerousUrl)
            .Add(x => x.Download, true)
            .Add(x => x.DownloadUrl, dangerousUrl));

        Assert.DoesNotContain("javascript:", audio.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("vbscript:", audio.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("16/9; background:url(javascript:alert(1))")]
    [InlineData("1/1} body { display:none")]
    [InlineData("expression(alert(1))")]
    public void Video_player_refuses_css_injection_in_aspect_ratio(string badRatio)
    {
        var video = Render<KlyVideoPlayer>(p => p
            .Add(x => x.Src, "/media/demo.mp4")
            .Add(x => x.AspectRatio, badRatio));

        Assert.DoesNotContain("javascript:", video.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("expression(", video.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("display:none", video.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void File_preview_refuses_dangerous_urls_and_encodes_xss_in_csv_and_code()
    {
        var provider = Render<KlyFilePreviewProvider>();
        var service = Services.GetRequiredService<FilePreviewService>();

        service.Open(new FilePreviewFile
        {
            Name = "<script>alert(1)</script>.csv",
            Src = "javascript:alert(1)",
            DownloadUrl = "javascript:alert(2)",
            Content = "col\n<img src=x onerror=alert(3)>",
        });
        provider.Render();

        Assert.DoesNotContain("javascript:alert", provider.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(provider.FindAll("script"));
        Assert.Empty(provider.FindAll("img[onerror]"));
    }

    [Fact]
    public void Code_block_encodes_script_tags_and_event_handlers_in_highlighted_output()
    {
        var code = Render<KlyCodeBlock>(p => p
            .Add(x => x.Language, CodeLanguage.Html)
            .Add(x => x.Code, "<script>window.__xss=1</script><img src=x onerror=alert(1)>"));

        Assert.Empty(code.FindAll("script"));
        Assert.Empty(code.FindAll("img"));
        Assert.Contains("window.__xss=1", code.Find("[data-slot=code-value]").TextContent);
    }
}
