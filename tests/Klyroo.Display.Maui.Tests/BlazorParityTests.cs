using System.Globalization;

namespace Klyroo.Display.Maui.Tests;

/// <summary>The fixes of the Blazor controls, ported to the native views: each test pins the behavior the Blazor side got.</summary>
public class BlazorParityTests
{
    static BlazorParityTests()
    {
        TestSupport.InstallDispatcher();
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    private static readonly DisplayTexts French = new()
    {
        FileSizeUnits = ["o", "Ko", "Mo", "Go", "To"],
        FileKind = kind => kind switch
        {
            FilePreviewKind.Pdf => "PDF",
            FilePreviewKind.Image => "Image",
            FilePreviewKind.Office => "Document Office",
            _ => "Fichier",
        },
        CsvColumnsTruncated = (shown, total) => $"{shown} premières colonnes sur {total}",
    };

    private static (KlyOverlayHost Host, KlyFilePreviewProvider Provider, List<string> Opened) Hosted()
    {
        var provider = new KlyFilePreviewProvider();
        var opened = new List<string>();
        provider.Opener = src =>
        {
            opened.Add(src);
            return Task.CompletedTask;
        };
        var host = new KlyOverlayHost { Content = new VerticalStackLayout { Children = { provider } } };
        return (host, provider, opened);
    }

    // --- Secret -----------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Secret_block_masks_a_new_value_again_after_a_reveal()
    {
        var block = new KlySecretBlock { Value = "sk-1111111111aaaa" };
        block.ToggleButton.SendClicked();
        Assert.True(block.IsRevealed);
        Assert.Equal("sk-1111111111aaaa", block.Shown);

        block.Value = "sk-2222222222bbbb";

        Assert.False(block.IsRevealed);
        Assert.Equal("••••••••bbbb", block.Shown);
        Assert.Equal("Reveal", block.ToggleButton.Text);
        Assert.DoesNotContain(TestSupport.Texts(block), t => t.Contains("2222", StringComparison.Ordinal));
    }

    [Fact]
    public void Secret_block_keeps_the_reveal_when_the_same_value_is_set_again()
    {
        var block = new KlySecretBlock { Value = "sk-1111111111aaaa" };
        block.ToggleButton.SendClicked();

        block.Value = "sk-1111111111aaaa";

        Assert.True(block.IsRevealed);
        Assert.Equal("sk-1111111111aaaa", block.Shown);
    }

    // --- Localized units and kinds -------------------------------------------------------------------------------------------------------

    [Fact]
    public void File_list_sizes_use_the_units_of_the_texts()
    {
        TestSupport.WithTexts(French, () =>
        {
            var list = new KlyFileList { Files = [new FilePreviewFile { Src = "/a.pdf", Size = 1_572_864 }, new FilePreviewFile { Src = "/b.txt", Size = 512 }] };

            Assert.Contains("1.5 Mo", TestSupport.Texts(list.Rows[0]));
            Assert.Contains("512 o", TestSupport.Texts(list.Rows[1]));
        });
    }

    [Fact]
    public void Meta_line_uses_the_kind_and_units_of_the_texts_and_the_culture_of_the_date()
    {
        TestSupport.WithTexts(French, () =>
        {
            var file = new FilePreviewFile { Src = "/a.pdf", Size = 1_572_864, UpdatedAt = new DateTimeOffset(2026, 1, 9, 0, 0, 0, TimeSpan.Zero) };

            Assert.Equal("PDF · 1,5 Mo · 09/01/2026", KlyFilePreviewProvider.MetaLine(file, CultureInfo.GetCultureInfo("fr-FR")));
            Assert.Equal("Document Office", KlyFilePreviewProvider.MetaLine(new FilePreviewFile { Src = "/a.docx" }));
            Assert.Equal("Fichier", KlyFilePreviewProvider.MetaLine(new FilePreviewFile { Src = "/a.zzz" }));
        });
    }

    [Fact]
    public void Meta_line_has_readable_kinds_by_default()
    {
        Assert.Equal("Office document", KlyFilePreviewProvider.MetaLine(new FilePreviewFile { Src = "/a.docx" }));
        Assert.Equal("CSV", KlyFilePreviewProvider.MetaLine(new FilePreviewFile { Src = "/a.csv" }));
        Assert.Equal("File", KlyFilePreviewProvider.MetaLine(new FilePreviewFile { Src = "/a.zzz" }));
    }

    [Fact]
    public void Details_use_the_kind_and_units_of_the_texts()
    {
        TestSupport.WithTexts(French, () =>
        {
            var (_, provider, _) = Hosted();
            provider.Service.Open(new FilePreviewFile { Src = "/report.docx", Size = 2048 });
            TestSupport.All<DisplayTextAction>(provider.Toolbar).Single(a => a.Text == DisplayTexts.Current.Details).SendClicked();

            var texts = TestSupport.Texts(provider.Details);
            Assert.Contains("Document Office", texts);
            Assert.Contains("2.0 Ko", texts);
        });
    }

    // --- CSV column cap --------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Csv_stage_draws_at_most_fifty_columns_and_says_so()
    {
        var (_, provider, _) = Hosted();
        var headers = string.Join(',', Enumerable.Range(1, 60).Select(i => $"h{i}"));
        var row = string.Join(',', Enumerable.Range(1, 60).Select(i => $"v{i}"));
        provider.Service.Open(new FilePreviewFile { Src = "/wide.csv", Content = headers + "\n" + row });

        var texts = TestSupport.Texts(provider.Stage);
        Assert.Contains("h50", texts);
        Assert.Contains("v50", texts);
        Assert.DoesNotContain("h51", texts);
        Assert.DoesNotContain("v60", texts);
        Assert.Contains("1 row · 60 columns · delimiter ','", texts);
        Assert.Contains("Showing first 50 of 60 columns", texts);
        var grid = TestSupport.All<Grid>(provider.Stage).First(g => g.ColumnDefinitions.Count > 1);
        Assert.Equal(KlyFilePreviewProvider.MaxCsvColumns + 1, grid.ColumnDefinitions.Count);
    }

    [Fact]
    public void Csv_stage_column_notice_is_localized_and_absent_for_narrow_files()
    {
        TestSupport.WithTexts(French, () =>
        {
            var (_, provider, _) = Hosted();
            var headers = string.Join(',', Enumerable.Range(1, 55).Select(i => $"h{i}"));
            provider.Service.Open(new FilePreviewFile { Src = "/wide.csv", Content = headers + "\n" + headers });

            Assert.Contains("50 premières colonnes sur 55", TestSupport.Texts(provider.Stage));
        });

        var (_, narrow, _) = Hosted();
        narrow.Service.Open(new FilePreviewFile { Src = "/narrow.csv", Content = "a,b\n1,2" });
        Assert.DoesNotContain(TestSupport.Texts(narrow.Stage), t => t.Contains("columns", StringComparison.Ordinal) && t.StartsWith("Showing", StringComparison.Ordinal));
    }

    // --- Safe addresses --------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JavaScript:alert(1)")]
    [InlineData(" java\tscript:alert(1)")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("data:image/svg+xml,<svg onload=alert(1)>")]
    public void Launcher_refuses_addresses_that_run_script(string src)
    {
        Assert.True(DisplayLauncher.IsRefused(src));
    }

    [Theory]
    [InlineData("https://x.test/a.pdf")]
    [InlineData("mailto:ana@x.test")]
    [InlineData("/files/a.pdf")]
    [InlineData("file:///tmp/a.pdf")]
    [InlineData("C:\\files\\a.pdf")]
    [InlineData("data:image/png;base64,iVBORw0KGgo=")]
    [InlineData("myapp://open/42")]
    [InlineData("reports/javascript:notes.txt")]
    public void Launcher_keeps_ordinary_addresses(string src)
    {
        Assert.False(DisplayLauncher.IsRefused(src));
    }

    [Fact]
    public void Preview_download_and_actions_never_open_a_script_address()
    {
        var (_, provider, opened) = Hosted();
        provider.Service.Open(new FilePreviewFile
        {
            Src = "/a.png",
            DownloadUrl = "javascript:alert(1)",
            Actions = [new FilePreviewAction { Label = "Share", Href = "vbscript:msgbox(1)" }],
        });

        TestSupport.All<DisplayTextAction>(provider.Toolbar).Single(a => a.Text == "Download").SendClicked();
        TestSupport.All<DisplayTextAction>(provider.Toolbar).Single(a => a.Text == "Share").SendClicked();
        provider.Service.Close();
        provider.Service.Open(new FilePreviewFile { Src = "https://x.test/b.png" });
        TestSupport.All<DisplayTextAction>(provider.Toolbar).Single(a => a.Text == "Download").SendClicked();

        Assert.Equal(["https://x.test/b.png"], opened);
    }

    [Fact]
    public async Task Launcher_does_not_call_the_opener_for_a_refused_address()
    {
        var opened = new List<string>();
        Task Open(string src)
        {
            opened.Add(src);
            return Task.CompletedTask;
        }

        Assert.False(await DisplayLauncher.OpenAsync("javascript:alert(1)", Open));
        Assert.True(await DisplayLauncher.OpenAsync("https://x.test", Open));
        Assert.Equal(["https://x.test"], opened);
    }
}
