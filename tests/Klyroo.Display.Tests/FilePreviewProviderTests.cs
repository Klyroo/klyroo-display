using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

public sealed class FilePreviewProviderTests : BunitContext
{
    public FilePreviewProviderTests()
    {
        Services.AddKlyrooDisplay();
        _module = JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js");
        _module.Mode = JSRuntimeMode.Loose;
    }

    private readonly BunitJSModuleInterop _module;

    private (IRenderedComponent<KlyFilePreviewProvider> Provider, FilePreviewService Service) RenderProvider()
    {
        var provider = Render<KlyFilePreviewProvider>();
        return (provider, Services.GetRequiredService<FilePreviewService>());
    }

    [Fact]
    public void Closing_the_preview_drops_the_expanded_state()
    {
        var (provider, service) = RenderProvider();
        var image = new FilePreviewFile { Src = "/files/photo.png" };

        service.Open(image);
        provider.Render();
        provider.Find("[data-slot=file-preview-expand]").Click();
        Assert.Equal("fullscreen", provider.Find("[data-slot=file-preview-provider]").GetAttribute("data-container"));

        provider.Find("[data-slot=file-preview-close]").Click();
        service.Open(image);
        provider.Render();

        Assert.Equal("modal", provider.Find("[data-slot=file-preview-provider]").GetAttribute("data-container"));
    }

    [Fact]
    public void The_header_of_the_preview_is_not_a_second_banner_of_the_page()
    {
        var (provider, service) = RenderProvider();

        service.Open(new FilePreviewFile { Src = "/files/notes.md" });
        provider.Render();

        // A <header> outside an article, aside, main, nav or section is the banner landmark: the page has its own.
        Assert.Empty(provider.FindAll("header"));
        Assert.Empty(provider.FindAll("[role=banner]"));
        Assert.Equal("DIV", provider.Find("[data-slot=file-preview-header]").TagName);
    }

    [Fact]
    public void Opening_the_preview_moves_the_focus_into_the_dialog_once()
    {
        var (provider, service) = RenderProvider();

        service.OpenGallery([new FilePreviewFile { Src = "/files/a.png" }, new FilePreviewFile { Src = "/files/b.png" }]);
        provider.Render();
        provider.Find("[data-slot=file-preview-next]").Click();

        var focus = JSInterop.VerifyFocusAsyncInvoke();
        Assert.Equal(1, JSInterop.Invocations.Count(i => i.Identifier == focus.Identifier));
        Assert.IsType<ElementReference>(focus.Arguments[0]);

        provider.Find("[data-slot=file-preview-close]").Click();
        service.Open(new FilePreviewFile { Src = "/files/c.png" });
        provider.Render();
        Assert.Equal(2, JSInterop.Invocations.Count(i => i.Identifier == focus.Identifier));
    }

    [Fact]
    public void Opening_traps_Tab_in_the_dialog_before_focusing_it_and_closing_gives_the_focus_back()
    {
        var (provider, service) = RenderProvider();

        service.Open(new FilePreviewFile { Src = "/files/photo.png" });
        provider.Render();

        var trap = Assert.Single(_module.Invocations, i => i.Identifier == "trapFocus");
        Assert.IsType<ElementReference>(trap.Arguments[0]);
        Assert.DoesNotContain(_module.Invocations, i => i.Identifier == "releaseFocus");
        var all = JSInterop.Invocations.ToList();
        Assert.True(all.IndexOf(trap) < all.FindIndex(i => i.Identifier.EndsWith("focus", StringComparison.OrdinalIgnoreCase) && i != trap));

        // A gallery step re-renders the same dialog: no second trap, no release.
        provider.Find("[data-slot=file-preview-close]").Click();
        provider.Render();
        Assert.Single(_module.Invocations, i => i.Identifier == "releaseFocus");

        service.Open(new FilePreviewFile { Src = "/files/b.png" });
        provider.Render();
        Assert.Equal(2, _module.Invocations.Count(i => i.Identifier == "trapFocus"));
    }

    [Fact]
    public async Task Disposing_an_open_provider_drops_the_trap_without_moving_the_focus()
    {
        var (provider, service) = RenderProvider();
        service.Open(new FilePreviewFile { Src = "/files/photo.png" });
        provider.Render();

        await provider.Instance.DisposeAsync();

        var release = Assert.Single(_module.Invocations, i => i.Identifier == "releaseFocus");
        Assert.Equal(false, release.Arguments[0]);
    }

    [Fact]
    public void A_custom_action_with_a_link_renders_an_anchor_with_its_icon()
    {
        var (provider, service) = RenderProvider();
        FilePreviewFile? selected = null;
        service.Open(new FilePreviewFile
        {
            Src = "/files/report.pdf",
            Actions =
            [
                new FilePreviewAction { Label = "Open in editor", Icon = "external-link", Href = "/edit/report" },
                new FilePreviewAction { Label = "Share", OnSelect = f => { selected = f; return Task.CompletedTask; } },
            ],
        });
        provider.Render();

        var actions = provider.FindAll("[data-slot=file-preview-custom-action]");
        Assert.Equal("A", actions[0].TagName);
        Assert.Equal("/edit/report", actions[0].GetAttribute("href"));
        Assert.NotNull(actions[0].QuerySelector("svg"));
        Assert.Equal("BUTTON", actions[1].TagName);
        Assert.Null(actions[1].QuerySelector("svg"));

        actions[1].Click();
        Assert.Equal("/files/report.pdf", selected?.Src);
    }

    [Theory]
    [InlineData("", "0 lines")]
    [InlineData("single", "1 line")]
    [InlineData("first\r\nsecond\n", "2 lines")]
    [InlineData("a\nb\nc", "3 lines")]
    public void Text_files_count_their_lines(string content, string expected)
    {
        var (provider, service) = RenderProvider();
        service.Open(new FilePreviewFile { Src = "/files/notes.txt", Content = content });
        provider.Render();

        Assert.Equal(expected, provider.Find("[data-slot=text-line-count]").TextContent);
    }

    [Fact]
    public void Provider_texts_come_from_DisplayTexts()
    {
        Services.AddKlyrooDisplay(d => d.Texts("en", t => t with
        {
            ClosePreview = "Fermer",
            LineCount = n => $"{n} ligne(s)",
        }));
        var (provider, service) = RenderProvider();
        service.Open(new FilePreviewFile { Src = "/files/notes.txt", Content = "x" });
        provider.Render();

        Assert.Equal("Fermer", provider.Find("[data-slot=file-preview-close]").GetAttribute("aria-label"));
        Assert.Equal("1 ligne(s)", provider.Find("[data-slot=text-line-count]").TextContent);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JAVASCRIPT:alert(1)")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("data:image/svg+xml,<svg onload=alert(1)>")]
    public void Unsafe_urls_are_rejected_from_preview_and_actions(string unsafeUrl)
    {
        Assert.Null(FilePreviewService.SafeUrl(unsafeUrl));

        var (provider, service) = RenderProvider();
        service.Open(new FilePreviewFile
        {
            Src = unsafeUrl,
            Kind = FilePreviewKind.Pdf,
            Name = "hostile.pdf",
            Actions = [new FilePreviewAction { Label = "Run", Href = unsafeUrl }],
        });
        provider.Render();

        Assert.Empty(provider.FindAll("iframe"));
        Assert.NotEmpty(provider.FindAll("[data-slot=renderer-pdf-blocked]"));
        Assert.Empty(provider.FindAll("[data-slot=file-preview-download]"));
        var action = provider.Find("[data-slot=file-preview-custom-action]");
        Assert.Equal("BUTTON", action.TagName);
    }

    [Fact]
    public void Safe_aspect_ratio_rejects_css_injection()
    {
        Assert.Equal("16 / 9", FilePreviewService.SafeAspectRatio("16 / 9"));
        Assert.Equal("4/3", FilePreviewService.SafeAspectRatio(" 4/3 "));
        Assert.Equal("auto", FilePreviewService.SafeAspectRatio("auto"));
        Assert.Equal("16 / 9", FilePreviewService.SafeAspectRatio("16/9; background:url(javascript:alert(1))"));
    }

    [Fact]
    public void PdfPage_opens_a_pdf_on_the_requested_page()
    {
        var (provider, service) = RenderProvider();

        service.Open(new FilePreviewFile { Src = "/files/a.pdf" }, new FilePreviewOptions { PdfPage = 2 });
        provider.Render();

        var src = provider.Find("[data-slot=renderer-pdf] iframe").GetAttribute("src");
        Assert.NotNull(src);
        Assert.EndsWith("#page=2&view=FitH", src, StringComparison.Ordinal);
    }

    [Fact]
    public void PdfPage_is_ignored_when_the_pdf_url_already_has_a_fragment()
    {
        var (provider, service) = RenderProvider();

        service.Open(new FilePreviewFile { Src = "/files/a.pdf#page=5" }, new FilePreviewOptions { PdfPage = 2 });
        provider.Render();

        Assert.Equal("/files/a.pdf#page=5", provider.Find("[data-slot=renderer-pdf] iframe").GetAttribute("src"));
    }
}
