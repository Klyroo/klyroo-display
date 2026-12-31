# Guides

Task-oriented recipes. Each one is complete and compiled against the current code. They assume the setup from [Getting started](getting-started.md): `AddKlyrooDisplay()` is registered, the namespaces are imported and the stylesheets are loaded.

- [Highlight a code sample](#highlight-a-code-sample)
- [Number the lines and emphasize some of them](#number-the-lines-and-emphasize-some-of-them)
- [Highlight code outside Blazor](#highlight-code-outside-blazor)
- [Add a language to the highlighter](#add-a-language-to-the-highlighter)
- [Mask a secret and let the user reveal it](#mask-a-secret-and-let-the-user-reveal-it)
- [Open files from an attachment list](#open-files-from-an-attachment-list)
- [Reveal a long file list a few files at a time](#reveal-a-long-file-list-a-few-files-at-a-time)
- [Preview a gallery with a converted Office document](#preview-a-gallery-with-a-converted-office-document)
- [Add buttons to the preview and choose its container](#add-buttons-to-the-preview-and-choose-its-container)
- [Preview CSV, Markdown and text that you already hold](#preview-csv-markdown-and-text-that-you-already-hold)
- [Display untrusted files](#display-untrusted-files)
- [Limit how many times a clip can be started](#limit-how-many-times-a-clip-can-be-started)
- [Detect file kinds and parse CSV on the server](#detect-file-kinds-and-parse-csv-on-the-server)
- [Restyle a block](#restyle-a-block)
- [Translate the built-in texts](#translate-the-built-in-texts)
- [Test your usage](#test-your-usage)

## Highlight a code sample

Goal: show a snippet with syntax colors, a label and a copy button.

```razor
<KlyCodeBlock Code="@Snippet" Language="CodeLanguage.CSharp" Label="Order.cs" />

@code {
    private const string Snippet = "public record Order(int Id) { public string Label => $\"Order {Id}\"; }";
}
```

`Language` is a `CodeLanguage`: `Bash`, `CSharp`, `Css`, `Html`, `JavaScript`, `Json`, `Less`, `Python`, `Scss`, `Sql`, `TypeScript`, `Xml` or `Yaml` (`CodeHighlighter.Languages` lists them). Without a `Language` the code is plain text, and `Label` defaults to the name of the language, or "Code". The text of the block stays plain text: selecting it and the copy button give the code as it is, and markup in the code is escaped. `Highlight="false"` and a code over 100,000 characters or 5,000 lines render without colors. The file preview highlights text files the same way, from the extension of the file name.

When the language comes from outside the program, such as a Markdown fence (`language-js`), a configuration value or a file name, resolve it first. A name that is not supported gives `null`, which is plain text:

```razor
<KlyCodeBlock Code="@file.Content" Language="CodeHighlighter.ResolveFileName(file.Name)" Label="@file.Name" />
```

`ResolveLanguage` takes a name, an alias or a file extension (`csharp`, `cs`, `ts`, `yml`, `.sh`, `language-py`, ignoring case) and `ResolveFileName` takes a file name or a URL.

## Number the lines and emphasize some of them

Goal: show a query with line numbers, and draw the eye to two of its lines in a tutorial.

```razor
<KlyCodeBlock Code="@Query" Language="CodeLanguage.Sql" LineNumbers
              HighlightLines="@([2, new CodeLineRange(4, 5)])" />

@code {
    private const string Query = "SELECT id, total\nFROM orders\nWHERE status = 'paid'\n  AND total > 100\n  AND shipped_at IS NULL;\n";
}
```

`HighlightLines` is a list of `CodeLineRange`, counted from 1 and inclusive at both ends: `2` is line 2 (an `int` converts to a one-line range) and `new CodeLineRange(4, 5)` is lines 4 and 5. An emphasized line gets a neutral fill and an accent marker in the gutter, and carries `data-highlighted="true"`. Lines past the end of the code are ignored. `LineNumbers` draws the numbers with CSS (`content: attr(data-line)`), so selecting and copying the code never picks them up. Either option makes the block write one element per line (`data-slot="code-line"`, with its number in `data-line`); without them the code is a flat run of tokens. Each line keeps its line break, so the text content is still exactly the code.

## Highlight code outside Blazor

Goal: color a snippet in an e-mail, a static page or a PDF, with no component.

```csharp
using Klyroo.Display;

var html = CodeHighlighter.Highlight("SELECT 1 -- one", CodeLanguage.Sql);
// <span data-token="keyword">SELECT</span> <span data-token="number">1</span> <span data-token="comment">-- one</span>
```

`Highlight` returns markup that is safe to place inside an element: every character of the code is escaped, so a `<script>` in the code stays text. Text with a category is wrapped in `<span data-token="keyword">` (`keyword`, `string`, `number`, `comment`, `type`, `function`, `property`, `tag` or `punctuation`), and the rest is bare. The spans carry no style, so you color them with your own CSS on `[data-token]`.

For your own rendering, `CodeHighlighter.Tokenize(code, language)` returns `CodeToken` values with a `CodeTokenKind` and a `Text`. The texts concatenate to exactly the code. Both methods live in `Klyroo.Display.Core`, they never throw, and they work in a NativeAOT app.

To color code without a string per token, `TokenizeSpans` gives `CodeTokenSpan` values, a kind with a start and a length in the code. Pass your own `List<CodeTokenSpan>` to reuse it between calls. A code of more than 100,000 characters or 5,000 lines stays plain: raise the limits of one call with `new CodeHighlightOptions { MaxLength = 500_000, MaxLines = 20_000 }`.

## Add a language to the highlighter

Goal: color a language that is not built in.

Write an `ICodeLanguageScanner`. It reads the code and emits the ranges that have a category to the `ICodeTokenSink`; what you do not emit is plain text:

```csharp
using Klyroo.Display;

public sealed class RobotsScanner : ICodeLanguageScanner
{
    public void Scan(ReadOnlySpan<char> source, ICodeTokenSink sink)
    {
        var start = 0;
        while (start < source.Length)
        {
            var length = source[start..].IndexOf('\n');
            var end = length < 0 ? source.Length : start + length;
            var line = source[start..end];
            if (line.StartsWith("#")) sink.Emit(CodeTokenKind.Comment, start, end);
            else if (line.IndexOf(':') is > 0 and var colon) sink.Emit(CodeTokenKind.Property, start, start + colon);
            start = end + 1;
        }
    }
}
```

Register it once at startup, with the names and extensions it answers to:

```csharp
var robots = new CodeLanguageId("robots");
CodeHighlighter.Register(robots, new RobotsScanner(), "robots.txt");

var html = CodeHighlighter.Highlight("# all\nDisallow: /admin", robots);
```

A `CodeLanguageId` names a language of yours or a built-in one (`CodeLanguageId.From(CodeLanguage.Sql)`). `CodeHighlighter.ResolveLanguageId("robots")` finds it from the name on a Markdown fence.

## Mask a secret and let the user reveal it

Goal: show an API key as `••••••••3210`, with a Reveal button and a copy button.

```razor
<KlySecretBlock Label="API key" Value="@ApiKey" VisibleChars="4" />

@code {
    [Parameter, EditorRequired] public string ApiKey { get; set; } = "";
}
```

The block shows eight bullets followed by the last `VisibleChars` characters (4 by default). A value that is not longer than `VisibleChars` is fully masked. While it is masked, only the bullets and those characters are in the page. Reveal and copy need an interactive render mode, so in static rendering the secret stays masked. The copy button copies the whole value, even while it is masked, and a secret is never highlighted.

The mask is a display feature and does not protect the value. In Interactive Server the value stays in server memory, but in WebAssembly it is in the browser's memory, and the copy button copies the real value. Do not send a secret to a client that must not hold it.

## Open files from an attachment list

Goal: a list of attachments that opens in the preview when clicked.

```razor
<KlyFileList Title="Attachments" Files="_attachments" />

@code {
    private readonly IReadOnlyList<FileListItem> _attachments =
    [
        new FileListItem(new FilePreviewFile { Src = "/files/spec.pdf", Name = "Specification.pdf", Size = 1_572_864 },
            Description: "Version 3", Icon: "lock", Tone: KlyColor.Warning),
        new FileListItem(new FilePreviewFile { Src = "/files/metrics.csv", Size = 18_400 }, Meta: "Updated today"),
        new FilePreviewFile { Src = "/api/files/8f2c", Name = "Q3 summary", Mime = "application/pdf" },
    ];
}
```

A `FileListItem` is a `FilePreviewFile` plus what the row shows besides it: `Description` (a line under the name, before the size), `Meta` (text at the end of the row, which falls back to the last-modified date of the file), `Icon` (an icon name shown in the badge instead of the extension) and `Tone` (a Klyroo.UI color for the badge, custom colors included). A plain `FilePreviewFile` converts to an item by itself, as the last entry does. Each row shows the badge (the extension of the name, or of `Mime` when the name has none, so the last file above says `PDF`), the name (the last segment of `Src` when `Name` is not set) and the size.

A click opens the files of all the items as a gallery, starting at the clicked one, when a `KlyFilePreviewProvider` is mounted and the page is interactive, with the same `FilePreviewFile` values the service takes (`Content`, `Rendition`, `Details` and the rest). Without a provider, or before the page is interactive, the name is a plain link to `Src`. Mount `<KlyFilePreviewProvider />` somewhere interactive, see [Getting started](getting-started.md#6-mount-the-file-preview-provider).

## Reveal a long file list a few files at a time

Goal: show three files and let the user load three more per click.

```razor
<KlyFileList Title="Documents" Files="_files" Max="3" Step="3" />

@code {
    private readonly IReadOnlyList<FileListItem> _files = [ /* FilePreviewFile values convert to items */ ];
}
```

`Max` sets how many files show first and `Step` how many each click on Show more adds. Without `Step`, one click shows everything. The gallery that a click opens always holds the whole list, hidden files included. Reveal state lives in the component, so it resets when the component is recreated.

## Preview a gallery with a converted Office document

Goal: open a Word document and an image in one overlay, with the document shown through its PDF conversion.

```razor
<KlyButton Label="Open documents" OnClick="OpenAll" />

@code {
    private void OpenAll()
    {
        var files = new List<FilePreviewFile>
        {
            new()
            {
                Src = "/files/contract.docx",
                Name = "contract.docx",
                Size = 48_213,
                UpdatedAt = new DateTimeOffset(2026, 11, 20, 9, 30, 0, TimeSpan.Zero),
                // The browser cannot render a .docx, so show a PDF conversion and keep the original for download.
                Rendition = new FilePreviewFile { Src = "/files/contract.pdf", Name = "contract.pdf" },
                Details = [new FilePreviewDetail("Owner", "Legal team")],
            },
            new() { Src = "/files/site-plan.png", Name = "site-plan.png" },
        };

        Preview.OpenGallery(files, new FilePreviewOptions { Index = 0, Loop = true, PdfPage = 2 });
    }
}
```

The provider cannot render `.docx`, so `Rendition` points at a PDF that stands in for it. The header shows a notice that the preview is converted and offers the original for download. With a `PdfPage`, the browser viewer opens on that page, unless the URL already contains a `#` fragment. With no `Mode`, the container comes from `ResolveContainer`: a drawer here, because the gallery contains a PDF. `Loop = true` makes Previous and Next wrap around.

Mount one `KlyFilePreviewProvider`, with the render mode of your pages, for the overlay to appear: see [Getting started](getting-started.md#6-mount-the-file-preview-provider).

## Add buttons to the preview and choose its container

Goal: let the user approve the file they are reading, and open it over the whole window.

```razor
<KlyButton Label="Review the contract" OnClick="Review" />

@code {
    private void Review() => Preview.Open(
        new FilePreviewFile
        {
            Src = "/files/contract.pdf",
            Name = "contract.pdf",
            Actions =
            [
                new FilePreviewAction { Label = "Approve", Icon = "check", OnSelect = ApproveAsync },
                new FilePreviewAction { Label = "Open the case", Href = "/cases/42" },
            ],
        },
        new FilePreviewOptions { Mode = FilePreviewContainer.Fullscreen });

    private Task ApproveAsync(FilePreviewFile file)
    {
        Preview.Close();
        return Task.CompletedTask;
    }
}
```

A `FilePreviewAction` shows in the header while its file is shown, so each file of a gallery has its own. With an `Href` it is a link, and `OnSelect` still runs on click.

`Mode` is a `FilePreviewContainer`: `Modal` is a centered dialog, `Drawer` a panel at the end edge and `Fullscreen` the whole window. Without a `Mode`, a gallery that contains a PDF, a CSV, a Markdown or a text file opens in a drawer, and any other in a modal.

## Preview CSV, Markdown and text that you already hold

Goal: preview an export without serving it as a file.

```razor
<KlyFilePreviewProvider MarkdownRenderer="RenderMarkdown" />

<KlyButton Label="Preview export" OnClick="OpenExport" />

@code {
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().DisableHtml().Build();

    private static string RenderMarkdown(string markdown) => Markdown.ToHtml(markdown, Pipeline);

    private void OpenExport()
    {
        // CSV, Markdown and text files are rendered from Content: the provider never downloads Src for them.
        var csv = "Region,Revenue\nEurope,148900\nUS,192400";
        var notes = "# Q3 notes\n\nRevenue grew in **both** regions.";

        Preview.OpenGallery(
        [
            new FilePreviewFile { Src = "/exports/q3.csv", Name = "q3.csv", Content = csv },
            new FilePreviewFile { Src = "/exports/q3.md", Name = "q3.md", Content = notes },
        ]);
    }
}
```

CSV, Markdown and text files render from `Content`, and the provider never downloads `Src` for them: without `Content` they show an empty table or an empty block. `Src` still serves the download link, so keep it meaningful.

Markdown is shown as source unless you give the provider a `MarkdownRenderer`, and then the user gets a Preview and a Source tab. The renderer's output is inserted as markup. The example uses Markdig with `DisableHtml()` so that raw HTML in the file is not passed through.

When the files come from your users, also sanitize the output (see [Display untrusted files](#display-untrusted-files)): a renderer that keeps raw HTML, an extension that writes attributes, or a link to `javascript:` would otherwise run script in your page. Set `SanitizeMarkdownHtml` on the provider, or once for the app in the options:

```csharp
builder.Services.AddKlyrooDisplay(d => d.SanitizeMarkdownHtml = MarkdownHtmlSanitizer.Sanitize);
```

`MarkdownHtmlSanitizer.Sanitize` is the built-in allow-list for Markdown output: it keeps headings, paragraphs, lists, task list checkboxes (always disabled), links and images with a safe address (relative, `http`, `https`, `mailto`, raster `data:image`), emphasis, code with its `language-*` class, quotes and tables, and drops everything else: `script`, `style`, `iframe`, `svg` and the other active elements with their content, event handlers, `style`, `id` and `class` attributes, `javascript:` and `data:text/html` addresses, comments. Every text and value is escaped again, and unclosed elements are closed. For richer HTML (inline styles, classes of your own), plug a full sanitizer instead: `d.SanitizeMarkdownHtml = html => new Ganss.Xss.HtmlSanitizer().Sanitize(html)`. The parameter of a provider wins over the options; without either, nothing changes and the HTML is inserted as the renderer wrote it.

The CSV table shows the first 1,000 rows, then says so in its footer.

## Display untrusted files

Goal: preview the files your users upload without letting one of them run script in your page.

Turn on the Markdown sanitizer for the whole app, in one line:

```csharp
builder.Services.AddKlyrooDisplay(d => d.SanitizeMarkdownHtml = MarkdownHtmlSanitizer.Sanitize);
```

The `MarkdownRenderer` of a provider returns HTML that is inserted into your page as markup. A Markdown file is text a user wrote, and Markdown allows raw HTML: with a renderer that keeps it, an extension that writes attributes, or a link to `javascript:`, a `<script>`, an `onerror` handler or a click runs with the rights of your page (its cookies, its tokens, its API). The sanitizer is off by default so the HTML of existing apps does not change; turn it on as soon as one Markdown file comes from a user, and keep a renderer that drops raw HTML too (Markdig `DisableHtml()`). [Preview CSV, Markdown and text that you already hold](#preview-csv-markdown-and-text-that-you-already-hold) lists what the built-in allow-list keeps.

What the provider already does, whatever the options:

- Every file, poster and action address goes through `FilePreviewService.SafeUrl`, which refuses `javascript:`, `vbscript:` and `data:` addresses other than media (`data:image/svg+xml` only in an `<img>`).
- Images are `<img>` elements, so an SVG file shows without running its script, and video and audio are `<video>` and `<audio>`.
- CSV and text files are shown from `Content` as text, escaped by Blazor, never as markup.

A PDF is shown by the built-in viewer of the browser, in an `iframe` that loads `Src`. The frame sends no `Referer` (`referrerpolicy="no-referrer"`, so the file host does not learn the address of your page) and gets no camera, microphone, location or screen capture (an `allow` attribute). It has no `sandbox`: the PDF viewer of Chrome refuses any sandboxed frame and shows "This page has been blocked by Chrome", whatever the flags, and the one of Firefox shows nothing without `allow-scripts allow-same-origin` (tested with Chrome 159 and Firefox 159). Change these attributes for the app, or for one provider with its `PdfFrame` parameter:

```csharp
builder.Services.AddKlyrooDisplay(d =>
{
    // Your file host checks the Referer header (hotlink protection): send the referrer the page policy allows.
    d.PdfFrame.ReferrerPolicy = null;
    // Src points at a pdf.js viewer page on another origin, which runs in a sandbox.
    d.PdfFrame.Sandbox = "allow-scripts allow-same-origin";
});
```

The frame shows whatever the address returns, so what makes a user's PDF safe is how the server sends it:

- **Serve user files from another origin** than your app: a storage host, or a subdomain without your cookies (`files.example.com`). A file that is not what it claims, an HTML page uploaded as `report.pdf`, then runs in that origin and cannot reach your page, its cookies or its API.
- **`Content-Type: application/pdf`**, from the content you checked when the file was uploaded (a PDF starts with `%PDF-`), never from the name the user gave it, and **`X-Content-Type-Options: nosniff`**, so the browser does not guess another type.
- **`Content-Security-Policy: sandbox`** on the response of the file (add `default-src 'none'`): an HTML or SVG document sent by mistake runs without script and in an origin of its own. Unlike the `sandbox` attribute of the frame, the viewers of Chrome and Firefox show a PDF sent with it.
- **`Content-Disposition: inline`** on the address the preview loads, or no `Content-Disposition` at all: `attachment` makes the browser download the file and the frame stays empty. Give the download link an address that answers with `attachment`.
- **`frame-src`** in the `Content-Security-Policy` of your app page, if it has one, must name the origin of the files (`frame-src https://files.example.com`), or the frame is blocked.

In ASP.NET Core, a branch of the pipeline can add the headers to every file it serves:

```csharp
app.UseWhen(context => context.Request.Path.StartsWithSegments("/files"), files => files.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.XContentTypeOptions = "nosniff";
    headers.ContentSecurityPolicy = "default-src 'none'; sandbox";
    headers["Cross-Origin-Resource-Policy"] = "same-site";
    await next(context);
}));
```

`Results.File(stream, "application/pdf")` sends no `Content-Disposition`, which displays inline; `Results.File(stream, "application/pdf", "report.pdf")` sends `attachment`, which downloads.

Klyroo.Display.Maui has no web view: a PDF opens with the app of the platform (`Launcher`), after the same address check, and its `MarkdownRenderer` returns a view rather than HTML, so neither the frame options nor the sanitizer apply there.

## Limit how many times a clip can be started

Goal: a listening exercise that lets the learner start a 30-second extract twice, without seeking.

```razor
<KlyAudioPlayer Src="/media/listening-1.mp3" Title="Listening extract 1"
                Start="15" End="45" MaxPlays="2" Seekable="false"
                @bind-Plays="_plays" OnLimitReached="OnLimitReached" />

@if (_exhausted)
{
    <p>You have used both plays.</p>
}

@code {
    private int _plays;
    private bool _exhausted;

    private void OnLimitReached() => _exhausted = true;
}
```

`Start` and `End` define the clip, so positions and the total length are relative to it (30 seconds here). `MaxPlays` caps the number of starts, and `@bind-Plays` keeps the count in your component: the player increments its own copy and raises `PlaysChanged`, and you pass the value back on each render. Once both plays are used and the second one ends, the player shows a locked state and raises `OnLimitReached`.

Play starts the extract at 15 seconds and the player pauses it at 45, which ends the play. The player needs an interactive render mode: under static server rendering the control bar shows but nothing plays. To end a play from your own code, for example when a timer runs out, call `CompletePlayAsync` on the component (reachable with `@ref`).

## Detect file kinds and parse CSV on the server

Goal: use the headless helpers in an API, with no Blazor involved.

```csharp
using Klyroo.Display;

// The MIME type wins over the extension, and parameters are ignored.
var fromMime = FilePreviewService.DetectKind("download", "text/csv; charset=utf-8");   // Csv

// A signed URL still gives its extension: the query string is ignored.
var fromUrl = FilePreviewService.DetectKind("https://cdn.example.com/a/report.PDF?token=abc");   // Pdf

// When neither tells the kind, state it.
var file = new FilePreviewFile { Src = "/api/files/8f2c", Name = "Q3 summary", Kind = FilePreviewKind.Pdf };
var kind = FilePreviewService.DetectKind(file);   // Pdf
```

`DetectKind` tries the explicit `Kind`, then the MIME type, then the extension of the name or URL (ignoring a query string or fragment), and returns `FilePreviewKind.Other` when nothing matches. A MIME type it does not recognize, such as `application/octet-stream`, falls through to the extension.

Parsing an uploaded file in a Minimal API:

```csharp
using Klyroo.Display;

app.MapPost("/preview/csv", async (HttpRequest request) =>
{
    using var reader = new StreamReader(request.Body);
    var table = FilePreviewService.ParseCsv(await reader.ReadToEndAsync(), request.Query["name"]);

    return Results.Ok(new
    {
        Delimiter = table.Delimiter.ToString(),
        table.Headers,
        RowCount = table.Rows.Count,
        table.Truncated,
    });
});
```

`ParseCsv` never throws on malformed input: an unterminated quote reads to the end of the text. It keeps at most `maxRows` data rows (1,000 by default) and sets `Truncated` when there were more. Rows are not padded, so a row can be shorter or longer than the header.

## Restyle a block

Goal: change the look of the code block for the whole app, and of one instance.

```csharp
builder.Services.AddKlyrooDisplay(d =>
{
    d.CodeBlock.Slot("label", "tracking-wide");
    d.CodeBlock.Slot("tokenKeyword", "font-semibold text-(--klyroo-primary-text)");
});
```

```razor
<KlyCodeBlock Code="@Snippet" Language="CodeLanguage.CSharp"
              Class="mt-8" Ui="@(new CodeBlockUi { Pre = "rounded-none", TokenString = "text-(--klyroo-warning-text)" })" />
```

The blocks follow the slot model of Klyroo.UI. `KlyrooDisplayOptions.CodeBlock`, `SecretBlock` and `FileList` are themes with named slots (for the code block: `root`, `header`, `label`, `copy`, `pre`, `line`, `lineHighlighted`, `lineNumbered` and a `token*` slot per token category), and the classes you add are merged after the defaults, the last class winning. `CodeBlockUi`, `SecretBlockUi` and `FileListUi` carry the same slots for one instance, and `Class` goes to the root slot last. The themes become read-only when the first component renders, so change them in `AddKlyrooDisplay`. Write every class in full: `klyroo-display.css` only contains the classes the library itself uses, so a new utility needs your own Tailwind build (see the Klyroo.UI documentation) or a CSS rule.

## Translate the built-in texts

Goal: change the labels, counters and accessible names that the components write themselves, in one language.

The components already speak the twelve languages of Klyroo.UI: each shows the `DisplayTexts` set of its current locale (`DisplayLocales.Fr`, `DisplayLocales.De`...), the locale its Klyroo.UI texts come from, so switching language with `KlyLocaleSelect` switches these labels too. English, French and German are reviewed by a native speaker; the other sets are drafts. To change some texts of a locale, give a function that returns the new set:

```csharp
builder.Services.AddKlyrooDisplay(d => d
    .Texts("fr", t => t with
    {
        ShowMore = n => $"Voir {n} de plus",
        NoPlaysLeft = "Vous avez utilisé toutes vos lectures",
        PlaysLeft = n => n == 1 ? "Encore 1 lecture" : $"Encore {n} lectures",
    })
    .Texts("de", t => t with { ClosePreview = "Schließen" }));
```

`DisplayTexts` is a record, so `with` keeps every text you do not name. A text with a number or a name is a function, which lets a language choose its plural forms and word order. A locale you added to Klyroo.UI ("fr-CA", "tlh") starts from the set `KlyLocales.ResolveCode` picks for it (French for "fr-CA", English for an unknown language), then the changes registered for its own code apply. The sets become read-only once a component has resolved a text, so register the changes in `AddKlyrooDisplay`. Titles, labels and values you pass to the components are shown as given.

## Test your usage

The state and helpers of `Klyroo.Display.Core` need no renderer, so test them with plain xUnit:

```csharp
using Klyroo.Display;
using Xunit;

namespace Snippets.Tests;

public sealed class CsvPreviewTests
{
    [Fact]
    public void Semicolon_delimited_text_is_detected_and_numeric_columns_are_flagged()
    {
        var table = FilePreviewService.ParseCsv("Item;Price\nDesk;299.90\nChair;149.00");

        Assert.Equal(';', table.Delimiter);
        Assert.Equal(["Item", "Price"], table.Headers);
        Assert.Equal(2, table.Rows.Count);
        Assert.False(table.NumericColumns[0]);
        Assert.True(table.NumericColumns[1]);
    }

    [Fact]
    public void Gallery_wraps_around_when_looping()
    {
        var preview = new FilePreviewService();
        preview.OpenGallery(
            [new FilePreviewFile { Src = "/a.png" }, new FilePreviewFile { Src = "/b.pdf" }],
            new FilePreviewOptions { Loop = true });

        preview.Next();
        preview.Next();

        Assert.Equal(0, preview.CurrentIndex);
    }
}
```

For components, use [bUnit](https://bunit.dev). Register `AddKlyrooDisplay()` on `Services` before rendering. A test that renders a player also needs `JSInterop.SetupModule("./_content/Klyroo.Display/klyroo-display-media.js").Mode = JSRuntimeMode.Loose;`, because the players import that module once interactive. Select elements by their `data-slot` attributes, which the components expose:

```csharp
using Bunit;
using Klyroo.Display;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Snippets.Tests;

public sealed class DisplayComponentTests : BunitContext
{
    public DisplayComponentTests()
    {
        Services.AddKlyrooDisplay();
    }

    [Fact]
    public void Emphasized_lines_are_marked_and_the_text_stays_the_code()
    {
        const string code = "SELECT 1\nFROM t\n";
        var cut = Render<KlyCodeBlock>(p => p
            .Add(x => x.Code, code)
            .Add(x => x.Language, CodeLanguage.Sql)
            .Add(x => x.HighlightLines, [2]));

        Assert.Equal("true", cut.FindAll("[data-slot=code-line]")[1].GetAttribute("data-highlighted"));
        Assert.Equal(code, cut.Find("[data-slot=code-value]").TextContent);
    }

    [Fact]
    public void Opening_a_file_shows_the_overlay_and_closing_removes_it()
    {
        var cut = Render<KlyFilePreviewProvider>();
        var preview = Services.GetRequiredService<FilePreviewService>();

        preview.Open(new FilePreviewFile { Src = "/files/notes.txt", Name = "notes.txt", Content = "Hello" });
        cut.Render();

        Assert.Equal("notes.txt", cut.Find("[data-slot=file-preview-title]").TextContent);

        cut.Find("[data-slot=file-preview-close]").Click();

        Assert.Empty(cut.FindAll("[data-slot=file-preview-provider]"));
    }
}
```

Rendering `KlyFilePreviewProvider` first matters: the service reports `IsMounted` from then on, and `Open` needs a mounted provider to show anything. The provider test calls `cut.Render()` after changing the service from outside the component, to be sure the markup is current. Both test classes above are compiled and run against this version of the library.
