using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

// The iframe of a PDF: no referrer and no powerful features by default, a sandbox only when asked for (the PDF viewer of Chrome refuses a sandboxed frame).
public sealed class PdfFrameTests : BunitContext
{
    private IElement Frame(PdfFrameOptions? parameter = null, Action<KlyrooDisplayOptions>? options = null, string name = "report.pdf")
    {
        Services.AddKlyrooDisplay(o => options?.Invoke(o));
        JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;
        var provider = Render<KlyFilePreviewProvider>(p => p.Add(x => x.PdfFrame, parameter));
        Services.GetRequiredService<FilePreviewService>().Open(new FilePreviewFile { Src = "/files/report.pdf", Name = name, Kind = FilePreviewKind.Pdf });
        provider.Render();
        return provider.Find("[data-slot=renderer-pdf] iframe");
    }

    [Fact]
    public void By_default_the_frame_sends_no_referrer_takes_powerful_features_away_and_is_not_sandboxed()
    {
        var frame = Frame();

        Assert.Equal("no-referrer", frame.GetAttribute("referrerpolicy"));
        Assert.Equal("camera 'none'; microphone 'none'; geolocation 'none'; display-capture 'none'", frame.GetAttribute("allow"));
        Assert.False(frame.HasAttribute("sandbox"));
        Assert.Equal("report.pdf", frame.GetAttribute("title"));
        Assert.Equal("/files/report.pdf", frame.GetAttribute("src"));
    }

    [Fact]
    public void The_options_set_the_frame_of_every_provider()
    {
        var frame = Frame(options: o =>
        {
            o.PdfFrame.Sandbox = "allow-scripts";
            o.PdfFrame.ReferrerPolicy = null;
            o.PdfFrame.Allow = null;
        });

        Assert.Equal("allow-scripts", frame.GetAttribute("sandbox"));
        Assert.False(frame.HasAttribute("referrerpolicy"));
        Assert.False(frame.HasAttribute("allow"));
    }

    [Fact]
    public void The_parameter_of_a_provider_wins_over_the_options()
    {
        var frame = Frame(new PdfFrameOptions { Sandbox = "" }, o => o.PdfFrame.Sandbox = "allow-scripts allow-same-origin");

        Assert.True(frame.HasAttribute("sandbox"));
        Assert.Equal("", frame.GetAttribute("sandbox"));
        Assert.Equal("no-referrer", frame.GetAttribute("referrerpolicy"));
    }

    [Fact]
    public void A_frame_always_has_a_title()
    {
        Assert.Equal("PDF", Frame(name: " ").GetAttribute("title"));
    }
}
