using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

// A file whose address SafeUrl refuses has no link. Its name is then a button when the preview can open it, so the keyboard
// reaches it, and plain text otherwise: an <a> without href can be clicked but not focused.
public sealed class FileListUnsafeLinkTests : BunitContext
{
    public FileListUnsafeLinkTests()
    {
        Services.AddKlyrooDisplay();
        JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task A_refused_address_is_a_button_that_opens_the_preview()
    {
        SetRendererInfo(new RendererInfo("Server", true));
        Render<KlyFilePreviewProvider>();
        var preview = Services.GetRequiredService<FilePreviewService>();
        var cut = Render<KlyFileList>(p => p.Add(x => x.Files, [
            new FilePreviewFile { Src = "/a.pdf" },
            new FilePreviewFile { Src = "javascript:alert(1)", Name = "b.pdf" },
        ]));

        var names = cut.FindAll("[data-slot=file-name]");
        Assert.Equal("a", names[0].TagName.ToLowerInvariant());
        Assert.Equal("/a.pdf", names[0].GetAttribute("href"));
        Assert.Equal("button", names[1].TagName.ToLowerInvariant());
        Assert.Equal("button", names[1].GetAttribute("type"));

        await names[1].ClickAsync();

        Assert.True(preview.IsOpen);
        Assert.Equal(1, preview.CurrentIndex);
    }

    [Fact]
    public void Without_a_preview_a_refused_address_is_plain_text()
    {
        var cut = Render<KlyFileList>(p => p.Add(x => x.Files, [new FilePreviewFile { Src = "javascript:alert(1)", Name = "b.pdf" }]));

        var name = cut.Find("[data-slot=file-name]");
        Assert.Equal("span", name.TagName.ToLowerInvariant());
        Assert.Equal("b.pdf", name.TextContent);
        Assert.Empty(cut.FindAll("a"));
    }
}
