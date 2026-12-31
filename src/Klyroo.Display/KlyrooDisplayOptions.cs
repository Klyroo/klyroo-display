using System.Collections.Concurrent;
using Klyroo.Display.Theming;
using Klyroo.UI.Theming;

namespace Klyroo.Display;

/// <summary>
/// Configuration of Klyroo.Display: the built-in texts of each locale. It is an extension of <see cref="KlyrooOptions"/>
/// (<see cref="KlyrooOptions.Extension{T}"/>). Configure it with <c>services.AddKlyrooDisplay(d =&gt; ...)</c>, in code shared by the
/// server and the WebAssembly client.
/// </summary>
public sealed class KlyrooDisplayOptions : Klyroo.UI.Theming.IKlyThemeExtension
{
    IEnumerable<Klyroo.UI.Theming.ComponentTheme> Klyroo.UI.Theming.IKlyThemeExtension.AllThemes => [CodeBlock, SecretBlock, FileList];

    /// <summary>Creates the options with the built-in texts of <see cref="DisplayLocales"/>.</summary>
    public KlyrooDisplayOptions() { }

    /// <summary>The look of <see cref="KlyCodeBlock"/>: its slots (<c>root</c>, <c>pre</c>, <c>line</c>, the <c>token*</c> colors...) with their default classes. Add classes in <c>AddKlyrooDisplay</c>.</summary>
    public ComponentTheme CodeBlock { get; } = DisplayThemes.CodeBlock();

    /// <summary>The look of <see cref="KlySecretBlock"/>. Add classes in <c>AddKlyrooDisplay</c>.</summary>
    public ComponentTheme SecretBlock { get; } = DisplayThemes.SecretBlock();

    /// <summary>The look of <see cref="KlyFileList"/>. Add classes in <c>AddKlyrooDisplay</c>.</summary>
    public ComponentTheme FileList { get; } = DisplayThemes.FileList();

    /// <summary>
    /// Opt-in: cleans the HTML the <c>MarkdownRenderer</c> of every <see cref="KlyFilePreviewProvider"/> produces before it is rendered, unless the provider sets its own
    /// <c>SanitizeMarkdownHtml</c>. Recommended whenever the Markdown files come from your users: <c>d.SanitizeMarkdownHtml = MarkdownHtmlSanitizer.Sanitize;</c>, or a full
    /// sanitizer such as <c>html =&gt; new Ganss.Xss.HtmlSanitizer().Sanitize(html)</c>. <see langword="null"/>, the default, renders the HTML as the renderer wrote it.
    /// </summary>
    public Func<string, string>? SanitizeMarkdownHtml { get; set; }

    /// <summary>
    /// The attributes of the <c>iframe</c> in which every <see cref="KlyFilePreviewProvider"/> shows a PDF, unless the provider sets its own <c>PdfFrame</c>:
    /// <c>referrerpolicy="no-referrer"</c> and an <c>allow</c> attribute that takes the camera, the microphone, the location and screen capture away from the
    /// frame, and no <c>sandbox</c>, which the PDF viewer of Chrome refuses. Change them in <c>AddKlyrooDisplay</c>: <c>d.PdfFrame.ReferrerPolicy = null;</c>.
    /// </summary>
    public PdfFrameOptions PdfFrame { get; set; } = new();

    private readonly object _gate = new();
    private readonly Dictionary<string, List<Func<DisplayTexts, DisplayTexts>>> _changes = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, DisplayTexts> _resolved = new(StringComparer.OrdinalIgnoreCase);
    private volatile bool _frozen;

    /// <summary>
    /// Changes the texts of a locale, like <see cref="KlyLocales.Extend"/> does for Klyroo.UI: <paramref name="change"/> receives the set the
    /// locale resolves to and returns the one to use, usually <c>t =&gt; t with { ... }</c>. <paramref name="localeCode"/> is a code of
    /// <see cref="KlyLocales.All"/> ("fr"), or the code of a locale you added ("en-AU", "tlh"): a locale without a set of its own starts from
    /// the set <see cref="KlyLocales.ResolveCode"/> picks for it, then its changes apply. The texts become read-only the first time a
    /// component resolves one.
    /// </summary>
    /// <returns>The same options, for chaining.</returns>
    /// <exception cref="InvalidOperationException">A component has already resolved a text.</exception>
    public KlyrooDisplayOptions Texts(string localeCode, Func<DisplayTexts, DisplayTexts> change)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localeCode);
        ArgumentNullException.ThrowIfNull(change);
        lock (_gate)
        {
            if (_frozen)
            {
                throw new InvalidOperationException($"{nameof(KlyrooDisplayOptions)}.{nameof(Texts)} cannot change once a component has resolved a text: the result of each locale is cached. Set it in AddKlyrooDisplay, before the app starts rendering.");
            }
            if (!_changes.TryGetValue(localeCode, out var list))
            {
                _changes[localeCode] = list = [];
            }
            list.Add(change);
        }
        return this;
    }

    /// <summary>The texts for a locale code (<see cref="KlyLocale.Code"/>), cached per code. The first call makes <see cref="Texts"/> read-only.</summary>
    internal DisplayTexts ResolveTexts(string localeCode)
    {
        // Read on every render: take the lock only the first time.
        if (!_frozen)
        {
            lock (_gate) _frozen = true;
        }
        return _resolved.GetOrAdd(localeCode, static (code, self) => self.Compute(code), this);
    }

    private DisplayTexts Compute(string localeCode)
    {
        var tables = DisplayLocales.Tables;
        var tableCode = KlyLocales.ResolveCode(localeCode, tables.Keys);
        var texts = tables[tableCode];
        foreach (var key in new[] { tableCode, localeCode }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (_changes.TryGetValue(key, out var changes))
            {
                foreach (var change in changes) texts = change(texts) ?? throw new InvalidOperationException($"A change of the texts of '{key}' returned null.");
            }
        }
        return texts;
    }
}
