namespace Klyroo.Display;

/// <summary>
/// Identifies a built-in (<see cref="CodeLanguage"/>) or user-registered language by its canonical lowercase name
/// (for example <c>"csharp"</c>, <c>"rust"</c> or a custom <c>"zig"</c>).
/// </summary>
public readonly record struct CodeLanguageId : IComparable<CodeLanguageId>
{
    private readonly string? _value;

    /// <summary>An empty language identifier representing plain text (no syntax highlighting).</summary>
    public static CodeLanguageId Plain => default;

    /// <summary>Creates a language identifier normalized to trimmed lowercase.</summary>
    /// <param name="value">The canonical language name.</param>
    /// <exception cref="ArgumentException"><paramref name="value"/> is null or whitespace.</exception>
    public CodeLanguageId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Language identifier cannot be null or whitespace.", nameof(value));
        }
        _value = value.Trim().ToLowerInvariant();
    }

    /// <summary>The normalized lowercase language identifier, or an empty string for <see cref="Plain"/>.</summary>
    public string Value => _value ?? "";

    /// <summary><see langword="true"/> when no language is specified (<see cref="Plain"/>).</summary>
    public bool IsEmpty => string.IsNullOrEmpty(_value);

    /// <summary>Creates a <see cref="CodeLanguageId"/> from a built-in <see cref="CodeLanguage"/>.</summary>
    /// <param name="language">The built-in language.</param>
    public static CodeLanguageId From(CodeLanguage language) => new(CodeHighlighter.Name(language));

    /// <summary>Explicitly converts a built-in <see cref="CodeLanguage"/> to its canonical <see cref="CodeLanguageId"/>.</summary>
    /// <param name="language">The built-in language.</param>
    public static explicit operator CodeLanguageId(CodeLanguage language) => From(language);

    /// <summary>Tries to map this identifier to a built-in <see cref="CodeLanguage"/>.</summary>
    /// <param name="language">When this method returns <see langword="true"/>, the matching built-in language.</param>
    /// <returns><see langword="true"/> when this identifier matches a built-in language; otherwise <see langword="false"/>.</returns>
    public bool TryAsBuiltIn(out CodeLanguage language)
    {
        if (!IsEmpty && CodeHighlighter.ResolveLanguage(Value) is { } builtIn)
        {
            language = builtIn;
            return true;
        }
        language = default;
        return false;
    }

    /// <inheritdoc />
    public int CompareTo(CodeLanguageId other) => StringComparer.Ordinal.Compare(Value, other.Value);

    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>
/// A zero-allocation slice descriptor of source code and its <see cref="CodeTokenKind"/>.
/// The spans returned by <see cref="CodeHighlighter.TokenizeSpans(string?, CodeLanguage?, CodeHighlightOptions?)"/> cover the input
/// contiguously in order without allocating per-token substrings.
/// </summary>
/// <param name="Kind">The category of the slice.</param>
/// <param name="Start">The zero-based character offset in the source code.</param>
/// <param name="Length">The number of characters in the slice. Always positive.</param>
public readonly record struct CodeTokenSpan(CodeTokenKind Kind, int Start, int Length)
{
    /// <summary>The exclusive end offset (<c>Start + Length</c>).</summary>
    public int End => Start + Length;

    /// <summary>Returns the character span covered by this token within <paramref name="source"/>.</summary>
    /// <param name="source">The original source text.</param>
    public ReadOnlySpan<char> Slice(ReadOnlySpan<char> source) => source.Slice(Start, Length);

    /// <summary>Materializes the substring covered by this token from <paramref name="source"/>.</summary>
    /// <param name="source">The original source text.</param>
    public string Slice(string source) => source.Substring(Start, Length);
}

/// <summary>Receives token ranges produced by an <see cref="ICodeLanguageScanner"/>.</summary>
public interface ICodeTokenSink
{
    /// <summary>Emits a token covering the half-open character range <c>[start, end)</c> of the source text.</summary>
    /// <param name="kind">The token category.</param>
    /// <param name="start">The zero-based inclusive start offset.</param>
    /// <param name="end">The zero-based exclusive end offset.</param>
    void Emit(CodeTokenKind kind, int start, int end);
}

/// <summary>A custom syntax scanner that can be registered with <see cref="CodeHighlighter.Register"/>.</summary>
public interface ICodeLanguageScanner
{
    /// <summary>Scans <paramref name="source"/> and emits token ranges to <paramref name="sink"/>. Unemitted gaps are automatically filled as <see cref="CodeTokenKind.Plain"/>.</summary>
    /// <param name="source">The source code to scan.</param>
    /// <param name="sink">The sink receiving token ranges.</param>
    void Scan(ReadOnlySpan<char> source, ICodeTokenSink sink);
}

/// <summary>Options controlling the size caps of <see cref="CodeHighlighter"/>.</summary>
public sealed record CodeHighlightOptions
{
    /// <summary>The default options (<see cref="CodeHighlighter.MaxLength"/> characters and <see cref="CodeHighlighter.MaxLines"/> lines).</summary>
    public static CodeHighlightOptions Default { get; } = new();

    /// <summary>The longest source code, in characters, to highlight. Defaults to <see cref="CodeHighlighter.MaxLength"/> (100,000). A longer code is returned as one plain token.</summary>
    public int MaxLength { get; init; } = CodeHighlighter.MaxLength;

    /// <summary>The largest number of lines to highlight. Defaults to <see cref="CodeHighlighter.MaxLines"/> (5,000). A longer code is returned as one plain token.</summary>
    public int MaxLines { get; init; } = CodeHighlighter.MaxLines;
}
