# Getting started

This tutorial builds a small order page: first the headless pieces in plain C#, then a Blazor page that shows a code sample, a masked key and the attachments of an order, and opens an invoice in the file preview overlay. It takes about ten minutes.

Check the [prerequisites](../README.md#prerequisites) first: the .NET 10 or .NET 11 SDK, and for the components a Blazor app with Klyroo.UI set up.

## 1. Install the packages

```bash
dotnet add package Klyroo.Display --prerelease
```

`Klyroo.Display` brings `Klyroo.Display.Core` and `Klyroo.UI` with it. If you only need the headless helpers, for example in an API or a worker, install the core alone:

```bash
dotnet add package Klyroo.Display.Core --prerelease
```

## 2. Try the headless core

`FilePreviewService` has static helpers that need no setup, and an instance that holds the state of a preview. `CodeHighlighter` colors code without any UI. All of them live in `Klyroo.Display.Core`, so this code runs in a console app as well as in Blazor. Paste the blocks of this step one after the other in the `Program.cs` of a console app that has `Klyroo.Display.Core`:

```csharp
using Klyroo.Display;

var csv = FilePreviewService.ParseCsv("Item;Price\nDesk;299.90\nChair;149.00", "catalog.csv");
Console.WriteLine($"{csv.Rows.Count} rows, delimiter '{csv.Delimiter}', price column numeric: {csv.NumericColumns[1]}");

Console.WriteLine(FilePreviewService.DetectKind("report.pdf"));      // Pdf
Console.WriteLine(FilePreviewService.FormatFileSize(1_572_864));     // 1.5 MB
```

`ParseCsv` detected the semicolon from the first line and flagged the `Price` column as numeric, because every value in it parses as a number. `DetectKind` looks at the extension here, and also accepts a MIME type, which takes precedence.

The highlighter takes a `CodeLanguage`. A name, an alias or a file extension that comes from outside, such as a Markdown fence or a file name, resolves to one:

```csharp
var language = CodeHighlighter.ResolveFileName("Program.cs");       // CodeLanguage.CSharp
if (language is { } known)
{
    Console.WriteLine(CodeHighlighter.Highlight("var n = 42;", known));
    // <span data-token="keyword">var</span> n <span data-token="punctuation">=</span> <span data-token="number">42</span><span data-token="punctuation">;</span>
}
```

`Highlight` returns escaped markup whose spans carry a `data-token` attribute and no style, so you color them with your own CSS. `CodeHighlighter.Tokenize` returns the same slices as typed `CodeToken` values.

The instance side is a small state machine. Opening a gallery, moving through it and closing it each raise `Changed`, which is how the Blazor provider knows to re-render:

```csharp
var preview = new FilePreviewService();
preview.Changed += () =>
    Console.WriteLine($"{preview.CurrentFile?.Name} ({preview.CurrentIndex + 1} of {preview.Files.Count})");

preview.OpenGallery(
    [
        new FilePreviewFile { Src = "/files/spec.pdf", Name = "spec.pdf" },
        new FilePreviewFile { Src = "/files/metrics.csv", Name = "metrics.csv" },
    ],
    new FilePreviewOptions { Loop = true });

preview.Next();
preview.Next();   // wraps around to the first file
preview.Close();
```

## 3. Register the services

`AddKlyrooDisplay` registers `FilePreviewService` as a scoped service and calls `AddKlyrooUi()` for you.

```csharp
using Klyroo.Display;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKlyrooDisplay();
```

In an Interactive WebAssembly or Auto app, make the same call in the client project as well, because components can render on either side and each side has its own container.

## 4. Add imports and stylesheets

In `_Imports.razor`:

```razor
@using Klyroo.UI
@using Klyroo.Display
```

Leave out a line that is already there.

In `App.razor`, inside `<head>`:

```razor
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.preflight.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.Display/klyroo-display.css"]" />
```

The first two come from Klyroo.UI, so an app where it is already set up has them: add the third after them. They define the theme tokens (`--klyroo-*`) and the base styles. `klyroo-display.css` holds the utility classes the components use, so without it they render unstyled. If your app compiles its own Tailwind, follow the Klyroo.UI documentation for importing the theme instead, see [Klyroo.UI](https://github.com/klyroo/klyroo-ui).

## 5. Show the order

Create `Components/Pages/OrderPage.razor`, a page that shows a highlighted query with two emphasized lines, a masked API key, the attachments of the order and a button that opens the invoice:

```razor
@page "/orders/1042"
@rendermode InteractiveServer
@inject FilePreviewService Preview

<KlyCodeBlock Code="@Query" Language="CodeLanguage.Sql" Label="Query behind this order" LineNumbers
              HighlightLines="@([2, new CodeLineRange(4, 5)])" />

<KlySecretBlock Label="Webhook key" Value="whsec_9f2c41d7a0b8" />

<KlyFileList Title="Attachments" Files="_attachments" />

<KlyButton Label="Preview invoice" OnClick="OpenInvoice" />

@code {
    private const string Query =
        "SELECT id, total\nFROM orders\nWHERE id = 1042\n  AND status = 'paid'\n  AND total > 100;\n";

    private readonly IReadOnlyList<FileListItem> _attachments =
    [
        new FilePreviewFile { Src = "/files/invoice-1042.pdf", Size = 183_204 },
        new FileListItem(
            new FilePreviewFile { Src = "/files/packing-list.csv", Size = 2_048, Content = "Item;Quantity\nLamp;2\nCable;5\n" },
            Description: "Items to pack"),
    ];

    private void OpenInvoice() =>
        Preview.Open(new FilePreviewFile { Src = "/files/invoice-1042.pdf", Name = "invoice-1042.pdf", Size = 183_204 });
}
```

A few things to notice:

- `Language` is a `CodeLanguage`, so a misspelled language does not compile. Without it the block shows plain text. The label defaults to the language name.
- `HighlightLines` takes line numbers counted from 1: a single line converts to a `CodeLineRange` by itself, and `new CodeLineRange(4, 5)` is a run. The emphasized lines get a neutral fill and an accent marker in the gutter, and the text you select and copy is still the code as given.
- `KlySecretBlock` writes only the bullets and the last four characters to the page while the value is masked. Reveal and the copy buttons need an interactive page: that is what `@rendermode` is for.
- Each file in the list shows an extension badge and its size. A click opens the whole list as a gallery at that file, once a `KlyFilePreviewProvider` is mounted. Until then the name is a plain link to the file.
- A CSV or text file is previewed from its `Content`, which you load yourself; `Src` is what Download gives. An image, a video or a PDF is loaded from `Src` by the browser.
- `Preview.Open` only changes state. Nothing appears until a `KlyFilePreviewProvider` is mounted, which is the next step.

## 6. Mount the file preview provider

Add the provider once, at the end of `Components/Layout/MainLayout.razor`:

```razor
<KlyFilePreviewProvider @rendermode="InteractiveServer" />
```

Give it the render mode of your pages. In the default Blazor Web App the layout is static even when the page is interactive, and a provider without a render mode would then have its own `FilePreviewService`: `Preview.Open` would show nothing. When the whole app is interactive (`<Routes @rendermode="InteractiveServer" />` in `App.razor`), write `<KlyFilePreviewProvider />`. A provider that takes a delegate, such as `MarkdownRenderer`, cannot have a render mode of its own: put it in the interactive page, or make the whole app interactive.

Run the app and open `/orders/1042`. The query is colored with two lines emphasized, the key is masked until you click Reveal, a click on an attachment opens the gallery, and the button opens a drawer with the invoice in the browser's PDF viewer. Put a PDF of your own at `wwwroot/files/invoice-1042.pdf` before you build: without it the drawer opens, but its frame shows the "not found" page of your app.

When a component shows but does nothing, look at the log of the app first: in Development it names the most common mistakes and the line that fixes them. The [FAQ](faq.md#troubleshooting) has the rest.

## Next steps

- A complete program to run from a clone of the repository, `dotnet run --project examples/FilePreviewCoreExample`: [`FilePreviewCoreExample`](https://github.com/Klyroo/klyroo-display/tree/main/examples/FilePreviewCoreExample) shows file kinds and sizes, a refused URL, a parsed CSV file, a gallery and highlighted code, without a page.
- [Guides](guides.md) for code samples, secrets, file lists, galleries, CSV preview, play limits and testing.
- [Concepts](concepts.md) for how the components, the highlighter, the service and the provider fit together.
- [Platforms](platforms.md) for render modes, .NET MAUI and NativeAOT.
- [API reference](api-reference.md) for every parameter and its default.
