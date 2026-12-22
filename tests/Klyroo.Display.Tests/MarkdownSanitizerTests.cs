using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Display.Tests;

// SanitizeMarkdownHtml cleans the HTML of the Markdown renderer before it is rendered; MarkdownHtmlSanitizer is the built-in allow-list for it.
public sealed class MarkdownSanitizerTests : BunitContext
{
    // A stand-in for a renderer that keeps raw HTML, as Markdig does without DisableHtml.
    private static string PassThrough(string markdown) => markdown;

    private const string Hostile = "<p>Hello <strong>world</strong></p><script>alert(1)</script><img src=x onerror=alert(2)><a href=\"javascript:alert(3)\">go</a>";

    private IRenderedComponent<KlyFilePreviewProvider> Preview(string content, Func<string, string>? sanitize = null, Action<KlyrooDisplayOptions>? options = null)
    {
        Services.AddKlyrooDisplay(o => options?.Invoke(o));
        JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;
        var provider = Render<KlyFilePreviewProvider>(p => p.Add(x => x.MarkdownRenderer, PassThrough).Add(x => x.SanitizeMarkdownHtml, sanitize));
        Services.GetRequiredService<FilePreviewService>().Open(new FilePreviewFile { Src = "/files/notes.md", Name = "notes.md", Content = content });
        provider.Render();
        return provider;
    }

    // --- The provider -------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Without_a_sanitizer_the_html_is_rendered_as_the_renderer_wrote_it()
    {
        var html = Preview(Hostile).Find("[data-slot=markdown-html]").InnerHtml;

        Assert.Contains("<script>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void The_sanitizer_of_the_provider_cleans_the_html()
    {
        var html = Preview(Hostile, MarkdownHtmlSanitizer.Sanitize).Find("[data-slot=markdown-html]").InnerHtml;

        Assert.Contains("<strong>world</strong>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onerror", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_sanitizer_of_the_options_applies_to_every_provider()
    {
        var html = Preview(Hostile, options: o => o.SanitizeMarkdownHtml = MarkdownHtmlSanitizer.Sanitize).Find("[data-slot=markdown-html]").InnerHtml;

        Assert.Contains("<strong>world</strong>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("script", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_sanitizer_of_the_provider_wins_over_the_options()
    {
        var html = Preview(Hostile, _ => "<p>replaced</p>", o => o.SanitizeMarkdownHtml = MarkdownHtmlSanitizer.Sanitize).Find("[data-slot=markdown-html]").InnerHtml;

        Assert.Equal("<p>replaced</p>", html.Trim());
    }

    [Fact]
    public void The_source_tab_still_shows_the_raw_markdown()
    {
        var cut = Preview(Hostile, MarkdownHtmlSanitizer.Sanitize);

        cut.Find("[data-slot=markdown-source-tab]").Click();

        Assert.Contains("<script>alert(1)</script>", cut.Find("[data-slot=markdown-source]").TextContent, StringComparison.Ordinal);
    }

    // --- MarkdownHtmlSanitizer ----------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_markdown_elements_survive_unchanged()
    {
        const string html =
            "<h2>Title</h2>\n<p>Some <em>text</em>, <strong>bold</strong>, <code>code</code> and <a href=\"https://example.com/a?b=1&amp;c=2\" title=\"t\">a link</a>.</p>\n" +
            "<ul>\n<li><input disabled=\"\" type=\"checkbox\" checked=\"\"> done</li>\n</ul>\n<ol start=\"3\">\n<li>three</li>\n</ol>\n" +
            "<pre><code class=\"language-csharp\">var x = 1 &lt; 2;\n</code></pre>\n<blockquote>\n<p>quote</p>\n</blockquote>\n" +
            "<table>\n<thead>\n<tr>\n<th align=\"right\">N</th>\n</tr>\n</thead>\n<tbody>\n<tr>\n<td align=\"right\">1</td>\n</tr>\n</tbody>\n</table>\n" +
            "<p><img src=\"/images/a.png\" alt=\"An image\"><br><del>gone</del> <sup>1</sup></p>\n<hr>";

        Assert.Equal(html, MarkdownHtmlSanitizer.Sanitize(html));
    }

    [Theory]
    [InlineData("<script>alert(1)</script><p>ok</p>", "<p>ok</p>")]
    [InlineData("<SCRIPT type=\"text/javascript\">alert(1)</SCRIPT >ok", "ok")]
    [InlineData("<style>body{display:none}</style>ok", "ok")]
    [InlineData("<iframe src=\"https://evil.example\"></iframe>ok", "ok")]
    [InlineData("<svg><script>alert(1)</script></svg>ok", "ok")]
    [InlineData("<math><mtext><img src=x onerror=alert(1)></mtext></math>ok", "ok")]
    [InlineData("<object data=\"x.swf\"><embed src=\"x.swf\"></object>ok", "ok")]
    [InlineData("<template><img src=x onerror=alert(1)></template>ok", "ok")]
    // The browser ends a noscript at the first </noscript>, even inside a quoted value, and so does the sanitizer: what follows is read as markup, and cleaned.
    [InlineData("<noscript><p title=\"</noscript><img src=x onerror=alert(1)>\"></noscript>ok", "<img src=\"x\">\"&gt;ok")]
    [InlineData("<!-- <script>alert(1)</script> -->ok", "ok")]
    [InlineData("<script>never closed", "")]
    public void Executable_and_hidden_elements_go_with_their_content(string html, string expected)
    {
        Assert.Equal(expected, MarkdownHtmlSanitizer.Sanitize(html));
    }

    [Theory]
    [InlineData("<a href=\"javascript:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\"JaVaScRiPt:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\"&#106;avascript:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\"java&#x09;script:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\" javascript:alert(1)\">x</a>", "<a>x</a>")]
    [InlineData("<a href=vbscript:msgbox(1)>x</a>", "<a>x</a>")]
    [InlineData("<a href=\"data:text/html,<script>alert(1)</script>\">x</a>", "<a>x</a>")]
    [InlineData("<a href=\"//evil.example\">x</a>", "<a>x</a>")]
    [InlineData("<img src=\"data:image/svg+xml,<svg onload=alert(1)>\">", "<img>")]
    [InlineData("<a href=\"mailto:ana@example.com\">mail</a>", "<a href=\"mailto:ana@example.com\">mail</a>")]
    [InlineData("<a href=\"#section\">x</a>", "<a href=\"#section\">x</a>")]
    [InlineData("<img src=\"data:image/png;base64,iVBORw0KGgo=\" alt=\"dot\">", "<img src=\"data:image/png;base64,iVBORw0KGgo=\" alt=\"dot\">")]
    public void Only_safe_addresses_are_kept(string html, string expected)
    {
        Assert.Equal(expected, MarkdownHtmlSanitizer.Sanitize(html));
    }

    [Theory]
    [InlineData("<img src=\"/a.png\" onerror=\"alert(1)\">", "<img src=\"/a.png\">")]
    [InlineData("<p onclick=\"alert(1)\" style=\"position:fixed\" id=\"x\" class=\"fixed inset-0\">p</p>", "<p>p</p>")]
    [InlineData("<code class=\"language-js evil\">c</code>", "<code>c</code>")]
    [InlineData("<p title='a\"b' lang=en>p</p>", "<p title=\"a&quot;b\" lang=\"en\">p</p>")]
    [InlineData("<input type=\"text\" value=\"x\">", "<input type=\"checkbox\" disabled>")]
    [InlineData("<td colspan=\"2\" align=\"javascript\">x</td>", "<td colspan=\"2\">x</td>")]
    [InlineData("<img src=\"/a.png\" width=\"100%\" height=\"20\">", "<img src=\"/a.png\" height=\"20\">")]
    public void Only_the_allowed_attributes_are_kept_and_escaped_again(string html, string expected)
    {
        Assert.Equal(expected, MarkdownHtmlSanitizer.Sanitize(html));
    }

    [Theory]
    [InlineData("<form action=\"/x\"><button formaction=\"javascript:alert(1)\">b</button></form>", "b")]
    [InlineData("<font color=red>red</font>", "red")]
    [InlineData("<scr<script>ipt>alert(1)</script>", "ipt&gt;alert(1)")]
    [InlineData("a < b > c & d &amp; e &#60;", "a &lt; b &gt; c &amp; d &amp; e &#60;")]
    [InlineData("<p>open <em>never closed", "<p>open <em>never closed</em></p>")]
    [InlineData("</div></p>stray<p>x</b></p>", "stray<p>x</p>")]
    [InlineData("<p>a</strong>b</p>", "<p>ab</p>")]
    [InlineData("<!DOCTYPE html><?xml version=\"1.0\"?><p>x</p>", "<p>x</p>")]
    public void Other_elements_lose_their_tags_and_the_markup_is_balanced(string html, string expected)
    {
        Assert.Equal(expected, MarkdownHtmlSanitizer.Sanitize(html));
    }

    [Fact]
    public void Empty_input_gives_an_empty_string()
    {
        Assert.Equal("", MarkdownHtmlSanitizer.Sanitize(null));
        Assert.Equal("", MarkdownHtmlSanitizer.Sanitize(""));
        Assert.Equal("plain text", MarkdownHtmlSanitizer.Sanitize("plain text"));
    }
}
