using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace Klyroo.Display;

/// <summary>A language <see cref="CodeHighlighter"/> can highlight. A code in no language (<see langword="null"/> where a <see cref="CodeLanguage"/>? is taken) is plain text.</summary>
public enum CodeLanguage
{
    /// <summary>Bash and other POSIX shells (<c>sh</c>, <c>zsh</c>, <c>shell</c>).</summary>
    Bash,

    /// <summary>C (<c>c</c>, <c>h</c>).</summary>
    C,

    /// <summary>C++ (<c>cpp</c>, <c>cxx</c>, <c>cc</c>, <c>hpp</c>, <c>hxx</c>, <c>c++</c>).</summary>
    Cpp,

    /// <summary>C# (<c>cs</c>, <c>csx</c>).</summary>
    CSharp,

    /// <summary>CSS.</summary>
    Css,

    /// <summary>Unified and git diffs (<c>diff</c>, <c>patch</c>).</summary>
    Diff,

    /// <summary>Dockerfiles and Containerfiles (<c>dockerfile</c>, <c>docker</c>, <c>containerfile</c>).</summary>
    Dockerfile,

    /// <summary>Go (<c>go</c>, <c>golang</c>).</summary>
    Go,

    /// <summary>GraphQL schemas and queries (<c>graphql</c>, <c>gql</c>).</summary>
    GraphQL,

    /// <summary>HTML and Razor (<c>htm</c>, <c>razor</c>, <c>cshtml</c>, <c>svg</c>): <c>script</c> and <c>style</c> contents are highlighted as JavaScript and CSS.</summary>
    Html,

    /// <summary>HTTP messages and <c>.http</c> REST Client files (<c>http</c>, <c>rest</c>).</summary>
    Http,

    /// <summary>INI, properties and dotenv files (<c>ini</c>, <c>cfg</c>, <c>conf</c>, <c>properties</c>, <c>env</c>, <c>editorconfig</c>).</summary>
    Ini,

    /// <summary>Java (<c>java</c>).</summary>
    Java,

    /// <summary>JavaScript (<c>js</c>, <c>jsx</c>, <c>mjs</c>, <c>cjs</c>).</summary>
    JavaScript,

    /// <summary>JSON, with comments (<c>jsonc</c>).</summary>
    Json,

    /// <summary>Kotlin (<c>kt</c>, <c>kts</c>).</summary>
    Kotlin,

    /// <summary>Less.</summary>
    Less,

    /// <summary>Markdown (<c>md</c>, <c>mdx</c>).</summary>
    Markdown,

    /// <summary>PowerShell (<c>ps1</c>, <c>psm1</c>, <c>psd1</c>, <c>pwsh</c>).</summary>
    PowerShell,

    /// <summary>Python (<c>py</c>).</summary>
    Python,

    /// <summary>Rust (<c>rs</c>).</summary>
    Rust,

    /// <summary>SCSS.</summary>
    Scss,

    /// <summary>SQL.</summary>
    Sql,

    /// <summary>Swift (<c>swift</c>).</summary>
    Swift,

    /// <summary>TOML (<c>toml</c>).</summary>
    Toml,

    /// <summary>TypeScript (<c>ts</c>, <c>tsx</c>, <c>mts</c>, <c>cts</c>).</summary>
    TypeScript,

    /// <summary>XML and its dialects (<c>xaml</c>, <c>csproj</c>, <c>props</c>, <c>xsd</c>).</summary>
    Xml,

    /// <summary>YAML (<c>yml</c>).</summary>
    Yaml,
}

/// <summary>The category of a <see cref="CodeToken"/>. A theme gives each category a color.</summary>
public enum CodeTokenKind
{
    /// <summary>Text with no special meaning: identifiers, whitespace, and everything in a language that is not highlighted.</summary>
    Plain,

    /// <summary>A reserved word, a literal such as <c>true</c> or <c>null</c>, a preprocessor directive, an at-rule or a document declaration.</summary>
    Keyword,

    /// <summary>A string or character literal, a regular expression literal, a heredoc body or an attribute value.</summary>
    String,

    /// <summary>A numeric literal, with its suffix or unit, and a hexadecimal color.</summary>
    Number,

    /// <summary>A line or block comment.</summary>
    Comment,

    /// <summary>The name of a type or class, or a class or identifier selector.</summary>
    Type,

    /// <summary>The name of a function or method, at its call or declaration.</summary>
    Function,

    /// <summary>A member, attribute, object key, decorator, CSS property or shell variable.</summary>
    Property,

    /// <summary>A markup tag name or a CSS element selector.</summary>
    Tag,

    /// <summary>An operator or a punctuation mark, grouped in runs.</summary>
    Punctuation,
}

/// <summary>A slice of source code and its category. The texts of the tokens of a code, in order, concatenate to exactly that code.</summary>
/// <param name="Kind">The category of the slice.</param>
/// <param name="Text">The slice. It is never empty.</param>
public readonly record struct CodeToken(CodeTokenKind Kind, string Text);

/// <summary>
/// A dependency-free syntax highlighter: it splits source code into <see cref="CodeToken"/> or allocation-free <see cref="CodeTokenSpan"/>
/// slices of a category, with hand-written scanners (no regular expressions, no reflection), so it is safe to trim and to compile ahead of time.
/// Custom languages can be registered at runtime through <see cref="Register"/>.
/// </summary>
/// <remarks>
/// <para>The scanners are lexical, not parsers: they recognize comments, strings, numbers, keywords and a few naming heuristics (a name followed
/// by <c>(</c> is a function, a capitalized name is a type). <see cref="Tokenize(string?, CodeLanguage?)"/> never throws, whatever the input: an
/// unterminated string or comment runs to the end of its line or of the code, and the tokens always concatenate to the input.</para>
/// <para>The work is capped: a code longer than <see cref="MaxLength"/> characters or <see cref="MaxLines"/> lines (or the limits in
/// <see cref="CodeHighlightOptions"/>), and a code with no language, come back as one <see cref="CodeTokenKind.Plain"/> token.</para>
/// </remarks>
public static class CodeHighlighter
{
    /// <summary>The longest code, in characters, that is highlighted by default (<c>100000</c>). A longer code is returned as one plain token.</summary>
    public const int MaxLength = 100_000;

    /// <summary>The largest number of lines of a code that is highlighted by default (<c>5000</c>). A longer code is returned as one plain token.</summary>
    public const int MaxLines = 5_000;

    private static readonly ConcurrentDictionary<string, ICodeLanguageScanner> CustomScanners = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, CodeLanguageId> CustomAliases = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, CodeLanguage> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["csharp"] = CodeLanguage.CSharp,
        ["cs"] = CodeLanguage.CSharp,
        ["c#"] = CodeLanguage.CSharp,
        ["csx"] = CodeLanguage.CSharp,
        ["cake"] = CodeLanguage.CSharp,
        ["javascript"] = CodeLanguage.JavaScript,
        ["js"] = CodeLanguage.JavaScript,
        ["jsx"] = CodeLanguage.JavaScript,
        ["mjs"] = CodeLanguage.JavaScript,
        ["cjs"] = CodeLanguage.JavaScript,
        ["node"] = CodeLanguage.JavaScript,
        ["typescript"] = CodeLanguage.TypeScript,
        ["ts"] = CodeLanguage.TypeScript,
        ["tsx"] = CodeLanguage.TypeScript,
        ["mts"] = CodeLanguage.TypeScript,
        ["cts"] = CodeLanguage.TypeScript,
        ["json"] = CodeLanguage.Json,
        ["jsonc"] = CodeLanguage.Json,
        ["json5"] = CodeLanguage.Json,
        ["webmanifest"] = CodeLanguage.Json,
        ["geojson"] = CodeLanguage.Json,
        ["html"] = CodeLanguage.Html,
        ["htm"] = CodeLanguage.Html,
        ["xhtml"] = CodeLanguage.Html,
        ["razor"] = CodeLanguage.Html,
        ["cshtml"] = CodeLanguage.Html,
        ["svg"] = CodeLanguage.Html,
        ["vue"] = CodeLanguage.Html,
        ["svelte"] = CodeLanguage.Html,
        ["xml"] = CodeLanguage.Xml,
        ["xaml"] = CodeLanguage.Xml,
        ["axaml"] = CodeLanguage.Xml,
        ["csproj"] = CodeLanguage.Xml,
        ["fsproj"] = CodeLanguage.Xml,
        ["vbproj"] = CodeLanguage.Xml,
        ["props"] = CodeLanguage.Xml,
        ["targets"] = CodeLanguage.Xml,
        ["xsd"] = CodeLanguage.Xml,
        ["xsl"] = CodeLanguage.Xml,
        ["xslt"] = CodeLanguage.Xml,
        ["rss"] = CodeLanguage.Xml,
        ["atom"] = CodeLanguage.Xml,
        ["plist"] = CodeLanguage.Xml,
        ["resx"] = CodeLanguage.Xml,
        ["nuspec"] = CodeLanguage.Xml,
        ["slnx"] = CodeLanguage.Xml,
        ["css"] = CodeLanguage.Css,
        ["scss"] = CodeLanguage.Scss,
        ["less"] = CodeLanguage.Less,
        ["sql"] = CodeLanguage.Sql,
        ["psql"] = CodeLanguage.Sql,
        ["mysql"] = CodeLanguage.Sql,
        ["pgsql"] = CodeLanguage.Sql,
        ["tsql"] = CodeLanguage.Sql,
        ["python"] = CodeLanguage.Python,
        ["py"] = CodeLanguage.Python,
        ["pyw"] = CodeLanguage.Python,
        ["python3"] = CodeLanguage.Python,
        ["bash"] = CodeLanguage.Bash,
        ["sh"] = CodeLanguage.Bash,
        ["zsh"] = CodeLanguage.Bash,
        ["shell"] = CodeLanguage.Bash,
        ["ksh"] = CodeLanguage.Bash,
        ["console"] = CodeLanguage.Bash,
        ["shellscript"] = CodeLanguage.Bash,
        ["yaml"] = CodeLanguage.Yaml,
        ["yml"] = CodeLanguage.Yaml,
        ["toml"] = CodeLanguage.Toml,
        ["rust"] = CodeLanguage.Rust,
        ["rs"] = CodeLanguage.Rust,
        ["go"] = CodeLanguage.Go,
        ["golang"] = CodeLanguage.Go,
        ["java"] = CodeLanguage.Java,
        ["c"] = CodeLanguage.C,
        ["h"] = CodeLanguage.C,
        ["cpp"] = CodeLanguage.Cpp,
        ["c++"] = CodeLanguage.Cpp,
        ["cc"] = CodeLanguage.Cpp,
        ["cxx"] = CodeLanguage.Cpp,
        ["hpp"] = CodeLanguage.Cpp,
        ["hxx"] = CodeLanguage.Cpp,
        ["hh"] = CodeLanguage.Cpp,
        ["kotlin"] = CodeLanguage.Kotlin,
        ["kt"] = CodeLanguage.Kotlin,
        ["kts"] = CodeLanguage.Kotlin,
        ["swift"] = CodeLanguage.Swift,
        ["powershell"] = CodeLanguage.PowerShell,
        ["ps1"] = CodeLanguage.PowerShell,
        ["psm1"] = CodeLanguage.PowerShell,
        ["psd1"] = CodeLanguage.PowerShell,
        ["pwsh"] = CodeLanguage.PowerShell,
        ["dockerfile"] = CodeLanguage.Dockerfile,
        ["docker"] = CodeLanguage.Dockerfile,
        ["containerfile"] = CodeLanguage.Dockerfile,
        ["diff"] = CodeLanguage.Diff,
        ["patch"] = CodeLanguage.Diff,
        ["markdown"] = CodeLanguage.Markdown,
        ["md"] = CodeLanguage.Markdown,
        ["mdx"] = CodeLanguage.Markdown,
        ["graphql"] = CodeLanguage.GraphQL,
        ["gql"] = CodeLanguage.GraphQL,
        ["ini"] = CodeLanguage.Ini,
        ["cfg"] = CodeLanguage.Ini,
        ["conf"] = CodeLanguage.Ini,
        ["properties"] = CodeLanguage.Ini,
        ["env"] = CodeLanguage.Ini,
        ["dotenv"] = CodeLanguage.Ini,
        ["editorconfig"] = CodeLanguage.Ini,
        ["gitconfig"] = CodeLanguage.Ini,
        ["http"] = CodeLanguage.Http,
        ["rest"] = CodeLanguage.Http,
    };

    /// <summary>Every built-in supported language, in alphabetical order of <see cref="Name"/>.</summary>
    public static IReadOnlyList<CodeLanguage> Languages { get; } =
    [
        CodeLanguage.Bash,
        CodeLanguage.C,
        CodeLanguage.Cpp,
        CodeLanguage.CSharp,
        CodeLanguage.Css,
        CodeLanguage.Diff,
        CodeLanguage.Dockerfile,
        CodeLanguage.Go,
        CodeLanguage.GraphQL,
        CodeLanguage.Html,
        CodeLanguage.Http,
        CodeLanguage.Ini,
        CodeLanguage.Java,
        CodeLanguage.JavaScript,
        CodeLanguage.Json,
        CodeLanguage.Kotlin,
        CodeLanguage.Less,
        CodeLanguage.Markdown,
        CodeLanguage.PowerShell,
        CodeLanguage.Python,
        CodeLanguage.Rust,
        CodeLanguage.Scss,
        CodeLanguage.Sql,
        CodeLanguage.Swift,
        CodeLanguage.Toml,
        CodeLanguage.TypeScript,
        CodeLanguage.Xml,
        CodeLanguage.Yaml,
    ];

    /// <summary>The canonical lowercase name of a built-in language (<c>csharp</c>, <c>typescript</c>, <c>rust</c>), as it is written in a <c>language-</c> class and a code block label.</summary>
    /// <param name="language">The language.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="language"/> is not a defined <see cref="CodeLanguage"/>.</exception>
    public static string Name(CodeLanguage language) => language switch
    {
        CodeLanguage.Bash => "bash",
        CodeLanguage.C => "c",
        CodeLanguage.Cpp => "cpp",
        CodeLanguage.CSharp => "csharp",
        CodeLanguage.Css => "css",
        CodeLanguage.Diff => "diff",
        CodeLanguage.Dockerfile => "dockerfile",
        CodeLanguage.Go => "go",
        CodeLanguage.GraphQL => "graphql",
        CodeLanguage.Html => "html",
        CodeLanguage.Http => "http",
        CodeLanguage.Ini => "ini",
        CodeLanguage.Java => "java",
        CodeLanguage.JavaScript => "javascript",
        CodeLanguage.Json => "json",
        CodeLanguage.Kotlin => "kotlin",
        CodeLanguage.Less => "less",
        CodeLanguage.Markdown => "markdown",
        CodeLanguage.PowerShell => "powershell",
        CodeLanguage.Python => "python",
        CodeLanguage.Rust => "rust",
        CodeLanguage.Scss => "scss",
        CodeLanguage.Sql => "sql",
        CodeLanguage.Swift => "swift",
        CodeLanguage.Toml => "toml",
        CodeLanguage.TypeScript => "typescript",
        CodeLanguage.Xml => "xml",
        CodeLanguage.Yaml => "yaml",
        _ => throw new ArgumentOutOfRangeException(nameof(language), language, "Not a defined CodeLanguage."),
    };

    /// <summary>
    /// Registers a custom <see cref="ICodeLanguageScanner"/> under <paramref name="language"/> and optional <paramref name="aliases"/>.
    /// Registering with an existing identifier replaces its scanner. Thread-safe and NativeAOT-compatible.
    /// </summary>
    /// <param name="language">The canonical language identifier (must not be <see cref="CodeLanguageId.Plain"/>).</param>
    /// <param name="scanner">The scanner implementation.</param>
    /// <param name="aliases">Optional additional names or file extensions that resolve to <paramref name="language"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="language"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="scanner"/> is <see langword="null"/>.</exception>
    public static void Register(CodeLanguageId language, ICodeLanguageScanner scanner, params ReadOnlySpan<string> aliases)
    {
        if (language.IsEmpty) throw new ArgumentException("Language identifier cannot be empty.", nameof(language));
        ArgumentNullException.ThrowIfNull(scanner);
        CustomScanners[language.Value] = scanner;
        CustomAliases[language.Value] = language;
        foreach (var alias in aliases)
        {
            var normalized = NormalizeAlias(alias);
            if (!string.IsNullOrEmpty(normalized))
            {
                CustomAliases[normalized] = language;
            }
        }
    }

    /// <summary>Removes a previously registered custom scanner and any aliases pointing to it.</summary>
    /// <param name="language">The canonical language identifier.</param>
    /// <returns><see langword="true"/> when a custom scanner was removed; otherwise <see langword="false"/>.</returns>
    public static bool Unregister(CodeLanguageId language)
    {
        if (language.IsEmpty) return false;
        var removed = CustomScanners.TryRemove(language.Value, out _);
        foreach (var (alias, id) in CustomAliases)
        {
            if (id == language) CustomAliases.TryRemove(alias, out _);
        }
        return removed;
    }

    /// <summary>Maps a language name, an alias or a file extension, which come from outside the program (a Markdown fence, a file name), to a built-in <see cref="CodeLanguage"/>.</summary>
    /// <param name="languageOrExtension">A name such as <c>csharp</c>, <c>c#</c>, <c>TSX</c>, <c>.yml</c> or <c>language-js</c>. The case, a leading dot and a <c>language-</c> prefix are ignored.</param>
    /// <returns>The language, or <see langword="null"/> when it is not a built-in language.</returns>
    public static CodeLanguage? ResolveLanguage(string? languageOrExtension)
    {
        var name = NormalizeAlias(languageOrExtension);
        return name is not null && Aliases.TryGetValue(name, out var language) ? language : null;
    }

    /// <summary>Maps a language name, alias or file extension to a <see cref="CodeLanguageId"/>, checking custom registrations first and built-in languages second.</summary>
    /// <param name="languageOrExtension">A language name, alias or extension.</param>
    /// <returns>The resolved <see cref="CodeLanguageId"/>, or <see langword="null"/> when unknown.</returns>
    public static CodeLanguageId? ResolveLanguageId(string? languageOrExtension)
    {
        var name = NormalizeAlias(languageOrExtension);
        if (name is null) return null;
        if (CustomAliases.TryGetValue(name, out var custom)) return custom;
        if (Aliases.TryGetValue(name, out var builtIn)) return CodeLanguageId.From(builtIn);
        return null;
    }

    /// <summary>Maps a file name or URL to a built-in <see cref="CodeLanguage"/>, from its extension or well-known file name (such as <c>Dockerfile</c>).</summary>
    /// <param name="fileNameOrUrl">A file name or URL. A query string or fragment is ignored.</param>
    /// <returns>The language, or <see langword="null"/> when the language is not supported.</returns>
    public static CodeLanguage? ResolveFileName(string? fileNameOrUrl)
    {
        var extension = FilePreviewService.ExtractExtension(fileNameOrUrl);
        if (extension is not null && ResolveLanguage(extension) is { } byExt) return byExt;
        return ResolveSpecialFileName(fileNameOrUrl);
    }

    /// <summary>Maps a file name or URL to a <see cref="CodeLanguageId"/>, checking custom registrations first and built-in languages second.</summary>
    /// <param name="fileNameOrUrl">A file name or URL. A query string or fragment is ignored.</param>
    /// <returns>The resolved <see cref="CodeLanguageId"/>, or <see langword="null"/> when unknown.</returns>
    public static CodeLanguageId? ResolveFileNameId(string? fileNameOrUrl)
    {
        var extension = FilePreviewService.ExtractExtension(fileNameOrUrl);
        if (extension is not null && ResolveLanguageId(extension) is { } byExt) return byExt;
        if (ExtractBaseName(fileNameOrUrl) is { } baseName)
        {
            if (CustomAliases.TryGetValue(baseName, out var custom)) return custom;
        }
        return ResolveSpecialFileName(fileNameOrUrl) is { } builtIn ? CodeLanguageId.From(builtIn) : null;
    }

    /// <summary>Whether <see cref="Tokenize(string?, CodeLanguage?)"/> would highlight this code: the language is set and the code is within the size caps.</summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language, or <see langword="null"/> for plain text.</param>
    public static bool CanHighlight([NotNullWhen(true)] string? code, [NotNullWhen(true)] CodeLanguage? language) =>
        CanHighlight(code, language, options: null);

    /// <summary>Whether <see cref="Tokenize(string?, CodeLanguage?, CodeHighlightOptions?)"/> would highlight this code under <paramref name="options"/>.</summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language, or <see langword="null"/> for plain text.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    public static bool CanHighlight([NotNullWhen(true)] string? code, [NotNullWhen(true)] CodeLanguage? language, CodeHighlightOptions? options) =>
        !string.IsNullOrEmpty(code) && language is not null && WithinCaps(code, options);

    /// <summary>Whether <see cref="Tokenize(string?, CodeLanguageId, CodeHighlightOptions?)"/> would highlight this code for a built-in or custom language.</summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language identifier.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    public static bool CanHighlight([NotNullWhen(true)] string? code, CodeLanguageId language, CodeHighlightOptions? options = null) =>
        !string.IsNullOrEmpty(code) && !language.IsEmpty && WithinCaps(code, options)
        && (CustomScanners.ContainsKey(language.Value) || Aliases.ContainsKey(language.Value));

    /// <summary>Splits source code into tokens.</summary>
    /// <param name="code">The source code. It may be malformed, truncated or not code at all.</param>
    /// <param name="language">The language, or <see langword="null"/> for plain text.</param>
    /// <returns>
    /// The tokens, in order: their texts concatenate to exactly <paramref name="code"/>. An empty or <see langword="null"/> code gives no token.
    /// A code that is not highlighted (no language, or over <see cref="MaxLength"/> characters or <see cref="MaxLines"/> lines) gives one <see cref="CodeTokenKind.Plain"/> token.
    /// </returns>
    public static IReadOnlyList<CodeToken> Tokenize(string? code, CodeLanguage? language) =>
        Tokenize(code, language, options: null);

    /// <summary>Splits source code into tokens with custom size caps.</summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language, or <see langword="null"/> for plain text.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    /// <returns>The tokens, in order.</returns>
    public static IReadOnlyList<CodeToken> Tokenize(string? code, CodeLanguage? language, CodeHighlightOptions? options)
    {
        if (string.IsNullOrEmpty(code)) return [];
        if (language is not { } canonical || !WithinCaps(code, options)) return [new CodeToken(CodeTokenKind.Plain, code)];
        try
        {
            var writer = new TokenWriter(code);
            Create(canonical, code, writer).Run();
            return writer.Finish(code);
        }
        catch (Exception)
        {
            // A scanner never throws by design; this keeps a bug in one from breaking the rendering of the code.
            return [new CodeToken(CodeTokenKind.Plain, code)];
        }
    }

    /// <summary>Splits source code into tokens for a built-in or custom registered <see cref="CodeLanguageId"/>.</summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language identifier (built-in or registered via <see cref="Register"/>).</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    /// <returns>The tokens, in order.</returns>
    public static IReadOnlyList<CodeToken> Tokenize(string? code, CodeLanguageId language, CodeHighlightOptions? options = null)
    {
        if (string.IsNullOrEmpty(code)) return [];
        if (language.IsEmpty || !WithinCaps(code, options)) return [new CodeToken(CodeTokenKind.Plain, code)];
        try
        {
            var writer = new TokenWriter(code);
            ScanById(code, language, writer);
            return writer.Finish(code);
        }
        catch (Exception)
        {
            return [new CodeToken(CodeTokenKind.Plain, code)];
        }
    }

    /// <summary>
    /// Splits source code into <see cref="CodeTokenSpan"/> slices without allocating per-token substrings.
    /// </summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language, or <see langword="null"/> for plain text.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    /// <returns>The token spans covering <paramref name="code"/> contiguously in order.</returns>
    public static IReadOnlyList<CodeTokenSpan> TokenizeSpans(string? code, CodeLanguage? language, CodeHighlightOptions? options = null)
    {
        var list = new List<CodeTokenSpan>();
        TokenizeSpans(code, language, list, options);
        return list;
    }

    /// <summary>
    /// Splits source code into <see cref="CodeTokenSpan"/> slices for a built-in or custom <see cref="CodeLanguageId"/> without allocating per-token substrings.
    /// </summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language identifier.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    /// <returns>The token spans covering <paramref name="code"/> contiguously in order.</returns>
    public static IReadOnlyList<CodeTokenSpan> TokenizeSpans(string? code, CodeLanguageId language, CodeHighlightOptions? options = null)
    {
        var list = new List<CodeTokenSpan>();
        TokenizeSpans(code, language, list, options);
        return list;
    }

    /// <summary>
    /// Allocation-free tokenization into a caller-owned <paramref name="destination"/> buffer.
    /// Clears <paramref name="destination"/> and appends <see cref="CodeTokenSpan"/> slices covering <paramref name="code"/> without allocating substrings.
    /// </summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language, or <see langword="null"/> for plain text.</param>
    /// <param name="destination">The reusable buffer that receives the token spans.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="destination"/> is <see langword="null"/>.</exception>
    public static void TokenizeSpans(string? code, CodeLanguage? language, List<CodeTokenSpan> destination, CodeHighlightOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(destination);
        destination.Clear();
        if (string.IsNullOrEmpty(code)) return;
        if (language is not { } canonical || !WithinCaps(code, options))
        {
            destination.Add(new CodeTokenSpan(CodeTokenKind.Plain, 0, code.Length));
            return;
        }
        try
        {
            var writer = new TokenWriter(code, destination);
            Create(canonical, code, writer).Run();
            writer.FinishSpans();
        }
        catch (Exception)
        {
            destination.Clear();
            destination.Add(new CodeTokenSpan(CodeTokenKind.Plain, 0, code.Length));
        }
    }

    /// <summary>
    /// Allocation-free tokenization into a caller-owned <paramref name="destination"/> buffer for a built-in or custom <see cref="CodeLanguageId"/>.
    /// </summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language identifier.</param>
    /// <param name="destination">The reusable buffer that receives the token spans.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="destination"/> is <see langword="null"/>.</exception>
    public static void TokenizeSpans(string? code, CodeLanguageId language, List<CodeTokenSpan> destination, CodeHighlightOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(destination);
        destination.Clear();
        if (string.IsNullOrEmpty(code)) return;
        if (language.IsEmpty || !WithinCaps(code, options))
        {
            destination.Add(new CodeTokenSpan(CodeTokenKind.Plain, 0, code.Length));
            return;
        }
        try
        {
            var writer = new TokenWriter(code, destination);
            ScanById(code, language, writer);
            writer.FinishSpans();
        }
        catch (Exception)
        {
            destination.Clear();
            destination.Add(new CodeTokenSpan(CodeTokenKind.Plain, 0, code.Length));
        }
    }

    /// <summary>
    /// Highlights a code as HTML-safe markup, for a page that is not rendered by Blazor (an e-mail, a static site, a PDF). Text that has a category is wrapped in
    /// <c>&lt;span data-token="keyword"&gt;</c> (<c>keyword</c>, <c>string</c>, <c>number</c>, <c>comment</c>, <c>type</c>, <c>function</c>, <c>property</c>, <c>tag</c> or
    /// <c>punctuation</c>), and plain text is bare. Every character of the code is escaped, so the result can be placed inside an element as it is.
    /// The spans carry no style: color them with your own CSS on <c>[data-token]</c>.
    /// </summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language of the code.</param>
    /// <returns>The markup. Its text, once the tags are removed and the entities decoded, is exactly <paramref name="code"/>.</returns>
    public static string Highlight(string code, CodeLanguage language) =>
        Highlight(code, language, options: null);

    /// <summary>Highlights a code as HTML-safe markup with custom size caps.</summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language of the code.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    /// <returns>The markup.</returns>
    public static string Highlight(string code, CodeLanguage language, CodeHighlightOptions? options)
    {
        ArgumentNullException.ThrowIfNull(code);
        var spans = TokenizeSpans(code, language, options);
        return RenderSpansHtml(code, spans);
    }

    /// <summary>Highlights a code as HTML-safe markup for a built-in or custom registered <see cref="CodeLanguageId"/>.</summary>
    /// <param name="code">The source code.</param>
    /// <param name="language">The language identifier.</param>
    /// <param name="options">Optional highlight limits. Defaults to <see cref="CodeHighlightOptions.Default"/>.</param>
    /// <returns>The markup.</returns>
    public static string Highlight(string code, CodeLanguageId language, CodeHighlightOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(code);
        var spans = TokenizeSpans(code, language, options);
        return RenderSpansHtml(code, spans);
    }

    private static string RenderSpansHtml(string code, IReadOnlyList<CodeTokenSpan> spans)
    {
        var html = new System.Text.StringBuilder(code.Length * 2);
        foreach (var token in spans)
        {
            if (token.Kind == CodeTokenKind.Plain)
            {
                AppendHtmlEncoded(html, code.AsSpan(token.Start, token.Length));
                continue;
            }
            html.Append("<span data-token=\"").Append(TokenName(token.Kind)).Append("\">");
            AppendHtmlEncoded(html, code.AsSpan(token.Start, token.Length));
            html.Append("</span>");
        }
        return html.ToString();
    }

    private static void AppendHtmlEncoded(System.Text.StringBuilder sb, ReadOnlySpan<char> text)
    {
        var last = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var encoded = text[i] switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                '"' => "&quot;",
                '\'' => "&#39;",
                _ => null,
            };
            if (encoded is null) continue;
            if (i > last) sb.Append(text.Slice(last, i - last));
            sb.Append(encoded);
            last = i + 1;
        }
        if (last < text.Length) sb.Append(text[last..]);
    }

    /// <summary>The value of the <c>data-token</c> attribute of a token category (<c>keyword</c>, <c>string</c>...); <c>plain</c> for <see cref="CodeTokenKind.Plain"/>.</summary>
    /// <param name="kind">The category.</param>
    public static string TokenName(CodeTokenKind kind) => kind switch
    {
        CodeTokenKind.Keyword => "keyword",
        CodeTokenKind.String => "string",
        CodeTokenKind.Number => "number",
        CodeTokenKind.Comment => "comment",
        CodeTokenKind.Type => "type",
        CodeTokenKind.Function => "function",
        CodeTokenKind.Property => "property",
        CodeTokenKind.Tag => "tag",
        CodeTokenKind.Punctuation => "punctuation",
        _ => "plain",
    };

    private static string? NormalizeAlias(string? languageOrExtension)
    {
        if (string.IsNullOrWhiteSpace(languageOrExtension)) return null;
        var name = languageOrExtension.Trim();
        if (name.StartsWith("language-", StringComparison.OrdinalIgnoreCase)) name = name["language-".Length..];
        name = name.TrimStart('.');
        return name.Length == 0 ? null : name;
    }

    private static string? ExtractBaseName(string? fileNameOrUrl)
    {
        if (string.IsNullOrWhiteSpace(fileNameOrUrl)) return null;
        var s = fileNameOrUrl.Trim();
        var q = s.IndexOfAny(['?', '#']);
        if (q >= 0) s = s[..q];
        var slash = s.LastIndexOfAny(['/', '\\']);
        if (slash >= 0) s = s[(slash + 1)..];
        return s.Length == 0 ? null : s;
    }

    private static CodeLanguage? ResolveSpecialFileName(string? fileNameOrUrl)
    {
        var baseName = ExtractBaseName(fileNameOrUrl);
        if (baseName is null) return null;
        if (baseName.Equals("Dockerfile", StringComparison.OrdinalIgnoreCase)
            || baseName.StartsWith("Dockerfile.", StringComparison.OrdinalIgnoreCase)
            || baseName.Equals("Containerfile", StringComparison.OrdinalIgnoreCase)
            || baseName.StartsWith("Containerfile.", StringComparison.OrdinalIgnoreCase))
        {
            return CodeLanguage.Dockerfile;
        }
        if (baseName.Equals(".editorconfig", StringComparison.OrdinalIgnoreCase)
            || baseName.Equals(".gitconfig", StringComparison.OrdinalIgnoreCase)
            || baseName.Equals(".env", StringComparison.OrdinalIgnoreCase)
            || baseName.StartsWith(".env.", StringComparison.OrdinalIgnoreCase))
        {
            return CodeLanguage.Ini;
        }
        return null;
    }

    private static bool WithinCaps(string code, CodeHighlightOptions? options)
    {
        var maxLength = options?.MaxLength ?? MaxLength;
        var maxLines = options?.MaxLines ?? MaxLines;
        if (maxLength < 0 || maxLines < 0 || code.Length > maxLength) return false;
        var lines = 1;
        foreach (var c in code)
        {
            if (c == '\n' && ++lines > maxLines) return false;
        }
        return true;
    }

    private static void ScanById(string code, CodeLanguageId language, TokenWriter writer)
    {
        var resolved = CustomAliases.TryGetValue(language.Value, out var mapped) ? mapped : language;
        if (CustomScanners.TryGetValue(resolved.Value, out var custom))
        {
            custom.Scan(code.AsSpan(), writer);
            return;
        }
        if (Aliases.TryGetValue(resolved.Value, out var builtIn))
        {
            Create(builtIn, code, writer).Run();
            return;
        }
        new PlainLexer(code, 0, code.Length, writer).Run();
    }

    private static Lexer Create(CodeLanguage language, string code, TokenWriter writer) => language switch
    {
        CodeLanguage.CSharp => new CSharpLexer(code, 0, code.Length, writer),
        CodeLanguage.JavaScript => new JavaScriptLexer(code, 0, code.Length, writer, typescript: false),
        CodeLanguage.TypeScript => new JavaScriptLexer(code, 0, code.Length, writer, typescript: true),
        CodeLanguage.Json => new JsonLexer(code, 0, code.Length, writer),
        CodeLanguage.Html => new MarkupLexer(code, 0, code.Length, writer, html: true),
        CodeLanguage.Xml => new MarkupLexer(code, 0, code.Length, writer, html: false),
        CodeLanguage.Css => new CssLexer(code, 0, code.Length, writer, CssDialect.Css),
        CodeLanguage.Scss => new CssLexer(code, 0, code.Length, writer, CssDialect.Scss),
        CodeLanguage.Less => new CssLexer(code, 0, code.Length, writer, CssDialect.Less),
        CodeLanguage.Sql => new SqlLexer(code, 0, code.Length, writer),
        CodeLanguage.Python => new PythonLexer(code, 0, code.Length, writer),
        CodeLanguage.Bash => new BashLexer(code, 0, code.Length, writer),
        CodeLanguage.Yaml => new YamlLexer(code, 0, code.Length, writer),
        CodeLanguage.Toml => new TomlLexer(code, 0, code.Length, writer),
        CodeLanguage.Rust => new RustLexer(code, 0, code.Length, writer),
        CodeLanguage.Go => new GoLexer(code, 0, code.Length, writer),
        CodeLanguage.Java => new JavaLexer(code, 0, code.Length, writer),
        CodeLanguage.C => new CCppLexer(code, 0, code.Length, writer, cpp: false),
        CodeLanguage.Cpp => new CCppLexer(code, 0, code.Length, writer, cpp: true),
        CodeLanguage.Kotlin => new KotlinLexer(code, 0, code.Length, writer),
        CodeLanguage.Swift => new SwiftLexer(code, 0, code.Length, writer),
        CodeLanguage.PowerShell => new PowerShellLexer(code, 0, code.Length, writer),
        CodeLanguage.Dockerfile => new DockerfileLexer(code, 0, code.Length, writer),
        CodeLanguage.Diff => new DiffLexer(code, 0, code.Length, writer),
        CodeLanguage.Markdown => new MarkdownLexer(code, 0, code.Length, writer),
        CodeLanguage.GraphQL => new GraphQLLexer(code, 0, code.Length, writer),
        CodeLanguage.Ini => new IniLexer(code, 0, code.Length, writer),
        CodeLanguage.Http => new HttpLexer(code, 0, code.Length, writer),
        _ => new PlainLexer(code, 0, code.Length, writer),
    };
}
