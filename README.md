# Klyroo.Display

Rich content for Blazor: a syntax-highlighted code block, a masked secret block, a file list with a file preview overlay, and audio and video players, with a UI-free core for code highlighting, file detection and CSV parsing.

[![CI](https://github.com/klyroo/klyroo-display/actions/workflows/ci.yml/badge.svg)](https://github.com/klyroo/klyroo-display/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Klyroo.Display.svg)](https://www.nuget.org/packages/Klyroo.Display)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/klyroo/klyroo-display/blob/main/LICENSE) [![Docs](https://img.shields.io/badge/docs-display.klyroo.xyz-ec4899)](https://display.klyroo.xyz/) [![Discord](https://img.shields.io/badge/discord-join%20the%20community-5865F2?logo=discord&logoColor=white)](https://klyroo.xyz/discord/) [![Good first issues](https://img.shields.io/github/issues/Klyroo/klyroo-display/good%20first%20issue?label=good%20first%20issues&color=7057ff)](https://github.com/Klyroo/klyroo-display/issues?q=is%3Aopen+label%3A%22good+first+issue%22)

[![The Klyroo.Display playground: a SQL code block with line numbers and two emphasized runs of lines, the tokens the highlighter found below it, the knobs on the left and the Razor code on the right](https://raw.githubusercontent.com/Klyroo/klyroo-display/main/.github/assets/playground-light.png)](https://klyroo.xyz/playground/display/)

**[Documentation](https://display.klyroo.xyz/)** · **[Open the playground](https://klyroo.xyz/playground/display/)** · [Getting started](docs/getting-started.md) · [Guides](docs/guides.md) · [Contributing](CONTRIBUTING.md) · **[Discord](https://klyroo.xyz/discord/)**

Some content needs more than markup: code that has to be colored, copied and annotated, a value that must stay masked until the user asks, a list of attachments that opens in a viewer, a clip with a play limit. Klyroo.Display ships those as distinct typed components, each with only the parameters it reads, and keeps the logic behind them in a core package with no UI dependency, so the highlighter and the file helpers also run in an API or a worker. File preview works through a service: you inject it, call `Open`, and a provider renders the overlay. The Blazor package targets Blazor Web Apps and declares support for .NET MAUI Blazor Hybrid platforms. The plain read-only blocks (alerts, statistics, tables, timelines and the like) are components of [Klyroo.UI](https://github.com/klyroo/klyroo-ui).

## Why Klyroo.Display

Code samples, masked keys, attachments and restricted media players look small, but each one hides details that are easy to get wrong when you build it by hand:

- **Highlighting runs in .NET.** `CodeHighlighter` is a C# scanner in the core package, so a code block is colored when the server renders it, in static server rendering too, and the same call returns escaped markup for an e-mail or a page Blazor does not render. The browser loads no script for it.
- **Copying gives the code exactly.** The tokens concatenate to the input and line numbers are drawn by CSS, so selecting the block or pressing its copy button never picks up numbers or markup, and a `<script>` in a sample stays text.
- **A masked secret stays out of the page.** While `KlySecretBlock` is masked, the markup holds the bullets and the last `VisibleChars` characters only; the copy button still copies the whole value, so the user never has to reveal it to use it.
- **One overlay previews every attachment.** Inject `FilePreviewService` and call `Open` or `OpenGallery`: `KlyFilePreviewProvider` picks the renderer from the file kind (PDF, image, video, audio, CSV, Markdown, text), the container from the gallery, and handles the keyboard, while a `Rendition` stands in for an Office file the browser cannot show.
- **URLs are checked before they render.** The components pass every file and media address through `FilePreviewService.SafeUrl`, which rejects `javascript:`, `vbscript:` and `data:text/html`, so a link that comes from user data cannot run script in your page. The frame of a PDF sends no referrer and gets no powerful features, and [Display untrusted files](docs/guides.md#display-untrusted-files) says how to turn on the Markdown sanitizer in one line and which headers make a user's file safe to serve.
- **Play limits are part of the player.** `Start` and `End` cut a clip, `MaxPlays` caps the starts, `Seekable="false"` locks the timeline, and `@bind-Plays` keeps the count in your component so you can store it, which turns an exam or listening exercise into a few parameters.

The [playground](https://klyroo.xyz/playground/display/) runs the real components in your browser: pick the code block, the secret block, the file list or a player, turn its knobs (language, emphasized lines, visible characters, play limit, locked timeline), and the component, the panel that explains it (the tokens the highlighter found, what the masked markup holds, the plays used) and the Razor code beside it all follow.

## What you can build

| You want | Start with |
| :--- | :--- |
| Documentation pages with colored code samples and a copy button | [Highlight a code sample](docs/guides.md#highlight-a-code-sample) |
| A tutorial that points the reader at specific lines of a snippet | [Number the lines and emphasize some of them](docs/guides.md#number-the-lines-and-emphasize-some-of-them) |
| Colored code in an e-mail, a static page or a PDF | [Highlight code outside Blazor](docs/guides.md#highlight-code-outside-blazor) |
| An API key settings page with a masked key and a copy button | [Mask a secret and let the user reveal it](docs/guides.md#mask-a-secret-and-let-the-user-reveal-it) |
| An attachments panel whose files open in a viewer | [Open files from an attachment list](docs/guides.md#open-files-from-an-attachment-list) |
| A document viewer that shows a Word file through its PDF conversion | [Preview a gallery with a converted Office document](docs/guides.md#preview-a-gallery-with-a-converted-office-document) |
| A listening exercise where each extract can be started twice | [Limit how many times a clip can be started](docs/guides.md#limit-how-many-times-a-clip-can-be-started) |
| An upload endpoint that checks the file kind and reads a CSV | [Detect file kinds and parse CSV on the server](docs/guides.md#detect-file-kinds-and-parse-csv-on-the-server) |

## Features

- **Syntax highlighting**: `KlyCodeBlock` colors C#, JavaScript, TypeScript, JSON, HTML, XML, CSS, SCSS, Less, SQL, Python, Bash and YAML from a typed `CodeLanguage`, with a label, a copy button, optional line numbers and emphasized lines (`HighlightLines`), and the file preview does the same from the file extension. The scanner is `CodeHighlighter` in `Klyroo.Display.Core`: dependency-free, trim and AOT safe, it never throws, and `CodeHighlighter.Highlight(code, language)` returns escaped markup for pages that Blazor does not render.
- **Secret values**: `KlySecretBlock` masks all but the last characters of a value, with a Reveal toggle and a copy button, and never highlights it.
- **File list and preview overlay**: `KlyFileList` lists files (`FileListItem`: a `FilePreviewFile` with an optional description, meta text, icon and tone) with an extension badge, a size and a date, and a click opens them as a gallery in the overlay. `KlyFilePreviewProvider` shows PDF, images, video, audio, CSV, Markdown and text in a modal, drawer or fullscreen panel, with keyboard navigation, image zoom and rotation, a details panel and downloads. Markdown your users write is cleaned by `SanitizeMarkdownHtml` (the built-in `MarkdownHtmlSanitizer`, or a sanitizer of your own) before it is shown.
- **Headless file helpers**: `Klyroo.Display.Core` detects a file kind from its MIME type or extension, parses CSV and TSV (RFC 4180 quoting, delimiter detection) and formats sizes, and it is NativeAOT compatible.
- **Audio and video players with clip and play-limit rules**: `KlyAudioPlayer` and `KlyVideoPlayer` play a clip window of a file, enforce a play quota and a non-seekable timeline, and report progress and the end of each play through callbacks. Their control bar has volume, speed, captions, picture-in-picture and fullscreen controls, and a compact size.
- **Themeable like Klyroo.UI**: each block has slots with default classes (`KlyrooDisplayOptions.CodeBlock`, `SecretBlock` and `FileList`) that you extend in `AddKlyrooDisplay`, and a typed `Ui` parameter (`CodeBlockUi`, `SecretBlockUi`, `FileListUi`) for one instance.
- **Translated texts**: the built-in labels follow the Klyroo.UI locale, with a `DisplayTexts` set for each of its twelve languages (English, French and German reviewed), and `AddKlyrooDisplay(d => d.Texts("fr", t => t with { ... }))` changes any of them.

## Packages

| Package | Description |
| :--- | :--- |
| [`Klyroo.Display.Core`](https://www.nuget.org/packages/Klyroo.Display.Core) | `CodeHighlighter` and `CodeLanguage`, `FilePreviewService`, file kind detection, CSV parser and the file and media models. No UI dependency. |
| [`Klyroo.Display`](https://www.nuget.org/packages/Klyroo.Display) | `KlyCodeBlock`, `KlySecretBlock`, `KlyFileList`, `KlyAudioPlayer`, `KlyVideoPlayer` and `KlyFilePreviewProvider` for Blazor. Builds on [Klyroo.UI](https://github.com/klyroo/klyroo-ui) and includes the Core package. |

For native .NET MAUI apps without a `BlazorWebView`, the repository also includes [`Klyroo.Display.Maui`](src/Klyroo.Display.Maui/README.md) (built from source over `Klyroo.Display.Core` and `Klyroo.UI.Maui`).

## Prerequisites

To use the library in an app:

- **The .NET 10 or .NET 11 SDK**, and an app that targets `net10.0` or `net11.0`. The packages are prereleases, so every `dotnet add package` command needs `--prerelease`.
- **`Klyroo.Display.Core`** alone (code highlighting, file kinds, CSV parsing, sizes) runs in any .NET 10 or .NET 11 app.
- **A Blazor app** for `Klyroo.Display`: a Blazor Web App or a .NET MAUI Blazor Hybrid app. The code, secret and file list blocks render in static server rendering; the media players, copy buttons, the Reveal toggle, Show more and the file preview need an interactive render mode. In a WebAssembly or Auto app, register the services in the server project and in the `.Client` project.
- **Klyroo.UI set up in the app.** `Klyroo.Display` brings the Klyroo.UI package, and `AddKlyrooDisplay()` registers its services, but the layout still needs the Klyroo.UI stylesheets in `<head>` and `<KlyApp>` around the body, as described in the [Klyroo.UI installation](https://github.com/klyroo/klyroo-ui#installation).
- **`<KlyFilePreviewProvider @rendermode="InteractiveServer" />` in the layout**, with the render mode of your pages, to open file previews (no render mode when the whole app is interactive), and a secure context (HTTPS or `localhost`) for the copy buttons, which use the clipboard API.
- **A browser with the native popover API**, which Klyroo.UI uses: Chrome and Edge 114, Safari 17 or Firefox 125, or later. In a .NET MAUI app, that means iOS or Mac Catalyst 17, or an Android System WebView 114 or later.
- **Network access on the first build** only if your app self-hosts web fonts (`KlyrooFont`), uses icons outside the built-in set, or compiles Tailwind (`KlyrooTailwind`): the build downloads them once and caches them under `obj/klyroo`. Node.js is not needed.

To build this repository you need the .NET 11 SDK (a newer SDK works too, see `global.json`) and a clone of `klyroo-ui` in the same parent folder: some projects reference it by relative path (`../klyroo-ui/...`). See [Contributing](https://github.com/klyroo/klyroo-display/blob/main/CONTRIBUTING.md).

## Installation

```bash
dotnet add package Klyroo.Display --prerelease
```

For code that has no UI, such as an API or a worker, install only the core:

```bash
dotnet add package Klyroo.Display.Core --prerelease
```

Register the services in `Program.cs`, and in the client project too when you use WebAssembly or Auto:

```csharp
using Klyroo.Display;

builder.Services.AddKlyrooDisplay();
```

Import the namespaces in `_Imports.razor`:

```razor
@using Klyroo.UI
@using Klyroo.Display
```

Load the stylesheets in `App.razor`, inside `<head>`. `klyroo-display.css` is the compiled Tailwind classes the components use:

```razor
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.preflight.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.Display/klyroo-display.css"]" />
```

## Quick start

Headless, with `Klyroo.Display.Core`:

```csharp
using Klyroo.Display;

var csv = FilePreviewService.ParseCsv("Item;Price\nDesk;299.90\nChair;149.00", "catalog.csv");
Console.WriteLine($"{csv.Rows.Count} rows, delimiter '{csv.Delimiter}', price column numeric: {csv.NumericColumns[1]}");

Console.WriteLine(FilePreviewService.DetectKind("report.pdf"));      // Pdf
Console.WriteLine(FilePreviewService.FormatFileSize(1_572_864));     // 1.5 MB

var language = CodeHighlighter.ResolveFileName("Program.cs");        // CodeLanguage.CSharp
Console.WriteLine(CodeHighlighter.Highlight("var n = 42;", language!.Value));
// <span data-token="keyword">var</span> n <span data-token="punctuation">=</span> <span data-token="number">42</span><span data-token="punctuation">;</span>
```

In a Blazor page:

```razor
<KlyCodeBlock Code="@Snippet" Language="CodeLanguage.Sql" Label="Query" LineNumbers
              HighlightLines="@([2, new CodeLineRange(4, 5)])" />

<KlySecretBlock Label="API key" Value="sk_test_9876543210" />

<KlyFileList Title="Attachments" Files="_files" />

@code {
    private const string Snippet = "SELECT id, total\nFROM orders\nWHERE status = 'paid'\n  AND total > 100\nORDER BY total DESC;\n";

    private readonly IReadOnlyList<FileListItem> _files =
    [
        new FilePreviewFile { Src = "/files/spec.pdf", Size = 1_572_864 },
        new FileListItem(new FilePreviewFile { Src = "/files/metrics.csv", Size = 18_400 }, Description: "March export"),
    ];
}
```

To preview files, add `<KlyFilePreviewProvider @rendermode="InteractiveServer" />` once to the layout, inject `FilePreviewService` where you need it and call `Open`. [Getting started](https://github.com/klyroo/klyroo-display/blob/main/docs/getting-started.md) builds that end to end.

## Documentation

| | |
| :--- | :--- |
| [Getting started](https://github.com/klyroo/klyroo-display/blob/main/docs/getting-started.md) | Step-by-step first integration |
| [Guides](https://github.com/klyroo/klyroo-display/blob/main/docs/guides.md) | Task-oriented recipes |
| [Concepts](https://github.com/klyroo/klyroo-display/blob/main/docs/concepts.md) | How the library works |
| [Platforms](https://github.com/klyroo/klyroo-display/blob/main/docs/platforms.md) | Render modes, .NET MAUI, NativeAOT |
| [API reference](https://github.com/klyroo/klyroo-display/blob/main/docs/api-reference.md) | Every public type and member |
| [FAQ](https://github.com/klyroo/klyroo-display/blob/main/docs/faq.md) | Troubleshooting and limitations |

## Compatibility

- .NET 10 and .NET 11: the packages target `net10.0` and `net11.0` (the tests run on `net11.0`), and building this repository needs the .NET 11 SDK (`global.json`).
- `Klyroo.Display.Core` runs anywhere .NET 10 or .NET 11 runs and is marked `IsAotCompatible` and `IsTrimmable`.
- `Klyroo.Display` renders in Interactive Server, WebAssembly, Auto and static server rendering. Copy buttons, the Reveal toggle, Show more, the player controls and the file preview overlay need an interactive render mode.
- `Klyroo.Display` declares `browser`, `ios`, `android`, `maccatalyst` and `windows` as supported platforms for .NET MAUI Blazor Hybrid. It is marked `IsTrimmable` but not `IsAotCompatible`.
- `Klyroo.Display` depends on `Klyroo.UI` for theming and the base components.

## Klyroo ecosystem

Klyroo is a family of independent .NET libraries that compose. Each one has its own repository, versions and releases.

| Library | Description |
| :--- | :--- |
| [Klyroo.UI](https://github.com/klyroo/klyroo-ui) | Accessible Blazor components for the web and .NET MAUI Blazor Hybrid, styled with Tailwind CSS v4 |
| [Klyroo.Query](https://github.com/klyroo/klyroo-query) | Typed query model, URL state sync, and IQueryable / EF Core execution |
| [Klyroo.Table](https://github.com/klyroo/klyroo-table) | Data lists with table and card-grid layouts, filters, selection and actions |
| [Klyroo.Form](https://github.com/klyroo/klyroo-form) | Schema-driven forms, validation and wizards |
| [Klyroo.Dashboard](https://github.com/klyroo/klyroo-dashboard) | Dashboard controller, filters and Blazor blocks: stats, gauges, charts, tables and feeds |
| **[Klyroo.Display](https://github.com/klyroo/klyroo-display)** | Code highlighting, file preview and audio and video players |
| [Klyroo.Spreadsheet](https://github.com/klyroo/klyroo-spreadsheet) | Import wizard for CSV, TSV, Excel and pasted data, with column and value mapping |
| [Klyroo.Guides](https://github.com/klyroo/klyroo-guides) | In-app guides: step-by-step tours across pages, a getting started checklist and progress per user |
| [Klyroo.Agent](https://github.com/klyroo/klyroo-agent) | Bridge that lets AI agents read and act on Klyroo forms, dashboards and imports |
| [Klyroo.Hotkey](https://github.com/klyroo/klyroo-hotkey) | Server-side .NET client for Hotkey cloud browsers, human handoffs and signed webhooks |
| [Klyroo.Stack](https://github.com/klyroo/klyroo-stack) | Meta-package, MCP documentation server and `dotnet new` templates |

## Contributing

Klyroo.Display is built in the open, and a contribution of any size helps, from a typo in a guide to a new language for the highlighter. A few places to start:

- **Pick a [good first issue](https://github.com/Klyroo/klyroo-display/issues?q=is%3Aopen+label%3A%22good+first+issue%22).** Each one names the files to touch and how to check the result, and you can ask questions on the issue itself.
- **Review a translation.** Only the English, French and German text sets have been reviewed by a native speaker (`DisplayLocales.ReviewedCodes`). If you read Arabic, Chinese, Dutch, Italian, Japanese, Portuguese, Russian or Spanish, a review of one file in `src/Klyroo.Display/Localization` is a complete pull request.
- **Bring the native MAUI controls closer to Blazor.** [`Klyroo.Display.Maui`](src/Klyroo.Display.Maui/README.md) lists how its controls differ from the Blazor components: some are web concepts that have no native equivalent, others are open work, such as the translated text sets of the Blazor package, which the native controls do not have.
- **Join the community on [Discord](https://klyroo.xyz/discord/).** Ask for help, show what you build with Klyroo, and talk with the people who write it.
- **Improve the documentation.** Every page of [display.klyroo.xyz](https://display.klyroo.xyz/) has an "Edit this page" link to its Markdown file in `docs/`, and a question in [Discussions](https://github.com/Klyroo/klyroo-display/discussions) shows us where a page leaves you guessing.

[CONTRIBUTING.md](https://github.com/klyroo/klyroo-display/blob/main/CONTRIBUTING.md) walks you from a fresh clone to an open pull request, with a map of the code. Please follow the [code of conduct](https://github.com/klyroo/klyroo-display/blob/main/CODE_OF_CONDUCT.md), and report security issues privately as described in [SECURITY.md](https://github.com/klyroo/klyroo-display/blob/main/SECURITY.md).

The [contributor graph](https://github.com/Klyroo/klyroo-display/graphs/contributors) lists everyone who has helped build Klyroo.Display.

[![Contributors to Klyroo.Display](https://contrib.rocks/image?repo=Klyroo/klyroo-display)](https://github.com/Klyroo/klyroo-display/graphs/contributors)

## License

[MIT](https://github.com/klyroo/klyroo-display/blob/main/LICENSE)
