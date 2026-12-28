using System.Globalization;
using System.Reflection;

namespace Klyroo.Display.Maui.Tests;

/// <summary>The tests read the English texts, and the controls follow the UI culture, which is the one of the machine that runs them: every test starts from the invariant one.</summary>
internal static class TestCulture
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void UseInvariantUiCulture()
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
    }
}

/// <summary>The texts of the native controls in the 12 locales of Klyroo.UI.</summary>
public class DisplayLocalesTests
{
    private static readonly string[] Codes = ["en", "fr", "de", "es", "it", "pt", "pt-BR", "nl", "ja", "zh-Hans", "ar", "ru"];

    private static void WithUiCulture(string name, Action body)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(name);
        try
        {
            body();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Every_locale_of_Klyroo_UI_has_a_complete_set()
    {
        Assert.Equal(Codes.Order(StringComparer.Ordinal), DisplayLocales.Tables.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(["en", "fr", "de"], DisplayLocales.ReviewedCodes);
        foreach (var (code, texts) in DisplayLocales.Tables)
        {
            foreach (var property in typeof(DisplayTexts).GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                IEnumerable<string> shown = property.GetValue(texts) switch
                {
                    string s => [s],
                    Func<int, string> f => [f(0), f(1), f(2), f(5), f(21), f(1500)],
                    Func<string, string> f => [f("Office")],
                    Func<string, string, string> f => [f("Office", "A")],
                    Func<int, int, string> f => [f(1, 1), f(2, 12), f(1500, 20000)],
                    Func<int, int, string, string> f => [f(1, 1, ","), f(2, 12, "tab")],
                    Func<FilePreviewKind, string> f => Enum.GetValues<FilePreviewKind>().Select(f),
                    IReadOnlyList<string> units => units.Count == 5 ? units : throw new InvalidOperationException("A file size has five units."),
                    _ => throw new InvalidOperationException($"{property.Name} has an unexpected type."),
                };
                Assert.All(shown, s => Assert.False(string.IsNullOrWhiteSpace(s), $"{code}.{property.Name}"));
            }
            if (code == "en") continue;
            // A translated set does not fall back to the English text, the native texts included.
            Assert.NotEqual(DisplayLocales.En.Reveal, texts.Reveal);
            Assert.NotEqual(DisplayLocales.En.Open, texts.Open);
            Assert.NotEqual(DisplayLocales.En.Download, texts.Download);
            Assert.NotEqual(DisplayLocales.En.NoPreviewHint, texts.NoPreviewHint);
        }
    }

    [Theory]
    [InlineData("fr-CA", "fr")]
    [InlineData("pt-BR", "pt-BR")]
    [InlineData("pt-PT", "pt")]
    [InlineData("zh-CN", "zh-Hans")]
    [InlineData("ar-MA", "ar")]
    [InlineData("en-GB", "en")]
    [InlineData("sv-SE", "en")]
    [InlineData("", "en")]
    public void A_culture_gets_the_set_of_its_language(string culture, string code) =>
        Assert.Same(DisplayLocales.Tables[code], DisplayLocales.Resolve(new CultureInfo(culture)));

    [Fact]
    public void The_controls_follow_the_UI_culture_until_the_app_sets_its_texts()
    {
        TestSupport.InstallDispatcher();
        WithUiCulture("fr-FR", () =>
        {
            Assert.Equal(DisplayLocales.Fr.Reveal, new KlySecretBlock { Value = "sk-1111111111aaaa" }.ToggleButton.Text);
            // Texts the app sets win over the culture.
            TestSupport.WithTexts(DisplayLocales.De, () => Assert.Equal(DisplayLocales.De.Reveal, new KlySecretBlock { Value = "sk-1111111111aaaa" }.ToggleButton.Text));
            Assert.Same(DisplayLocales.Fr, DisplayTexts.Current);
        });
        Assert.Same(DisplayLocales.En, DisplayTexts.Current);
        Assert.Throws<ArgumentNullException>(() => DisplayTexts.Current = null!);
    }

    [Theory]
    [InlineData("Office", "Converted preview · The original is an Office file.")]
    [InlineData("Image", "Converted preview · The original is an Image file.")]
    [InlineData("PDF", "Converted preview · The original is a PDF file.")]
    [InlineData("", "Converted preview · The original is a  file.")]
    public void The_english_notice_of_a_rendition_takes_the_article_of_the_kind(string kind, string expected) =>
        Assert.Equal(expected, DisplayLocales.En.ConvertedPreview(kind));
}
