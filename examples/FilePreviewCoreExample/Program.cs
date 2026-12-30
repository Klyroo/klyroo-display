using System.Globalization;
using Klyroo.Display;

// Klyroo.Display.Core without a page: what an upload endpoint, a mail or a native view model needs from the file preview
// and the code highlighter. Run it with: dotnet run --project examples/FilePreviewCoreExample
var culture = CultureInfo.InvariantCulture;

// 1. The kind of a file, from its MIME type, else from its name or URL. A signed URL still gives its extension.
FilePreviewFile[] files =
[
    new() { Src = "https://cdn.example.com/a/report.PDF?token=abc", Size = 1_843_200 },
    new() { Src = "/api/files/7", Name = "catalog", Mime = "text/csv; charset=utf-8", Size = 412 },
    new() { Src = "/files/site.zip", Size = 52_428_800 },
];
Console.WriteLine("Attachments");
foreach (var file in files)
{
    var name = file.Name ?? FilePreviewService.FileNameFromUrl(file.Src);
    Console.WriteLine($"  {name}: {FilePreviewService.DetectKind(file)}, {FilePreviewService.FormatFileSize(file.Size ?? 0, culture)}");
}

// 2. A URL that came from a user is checked before it reaches a link.
Console.WriteLine($"  javascript:alert(1) is {(FilePreviewService.SafeUrl("javascript:alert(1)") is null ? "refused" : "accepted")}");

// 3. A CSV file: the delimiter is found, quotes are read, and numeric columns are told apart so a view can align them.
var table = FilePreviewService.ParseCsv("Item;Price\n\"Desk; oak\";299.90\nChair;149.00", "catalog.csv");
Console.WriteLine();
Console.WriteLine($"Detected delimiter '{table.Delimiter}', {table.Rows.Count} rows, Price numeric={table.NumericColumns[1]}");
foreach (var row in table.Rows)
{
    Console.WriteLine($"  {row[0],-10} {row[1],8}");
}

// 4. A gallery without a component: the session a view model binds to.
var preview = new FilePreviewService();
preview.Changed += () => Console.WriteLine($"  showing {preview.CurrentIndex + 1} of {preview.Files.Count}");
Console.WriteLine();
Console.WriteLine("Gallery");
preview.OpenGallery(files, new FilePreviewOptions { Loop = true });
preview.Previous(); // wraps to the last file

// 5. Code as HTML, for a mail or a static page. Everything is escaped, and your CSS colors [data-token].
Console.WriteLine();
Console.WriteLine(CodeHighlighter.Highlight("SELECT name FROM users -- <all>", CodeLanguage.Sql));
