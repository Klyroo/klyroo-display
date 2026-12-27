using System.Net;
using System.Text;

namespace Klyroo.Display;

/// <summary>
/// An allow-list sanitizer for the HTML a Markdown renderer produces, for <c>KlyFilePreviewProvider.SanitizeMarkdownHtml</c>. It reads the HTML and writes it again: only the
/// elements Markdown produces (paragraphs, headings, lists, links, images, emphasis, code, quotes, tables, task list checkboxes...) and a few of their attributes survive,
/// every text and attribute value is escaped again, and nothing it did not recognize is copied through.
/// </summary>
/// <remarks>
/// <para>
/// Dropped with their content: <c>script</c>, <c>style</c>, <c>iframe</c>, <c>object</c>, <c>embed</c>, <c>svg</c>, <c>math</c>, <c>template</c>, <c>noscript</c>,
/// <c>textarea</c>, <c>select</c>, <c>title</c>, the frames and the comments. Dropped while their text is kept: any other element outside the list, such as <c>form</c>,
/// <c>button</c> or <c>font</c>. Dropped attributes: every event handler (<c>onclick</c>...), <c>style</c>, <c>id</c>, and <c>class</c> except a <c>language-*</c> class on
/// <c>code</c> and <c>pre</c> (classes of the page could lay the content over the app). A link keeps an <c>href</c> that <see cref="FilePreviewService.SafeUrl"/> accepts
/// (relative, <c>http</c>, <c>https</c>, <c>mailto</c>) and an image a <c>src</c> it accepts, with the raster <c>data:image</c> types; <c>javascript:</c>, <c>vbscript:</c>
/// and <c>data:text/html</c> are removed. A checkbox is always disabled. Unclosed elements are closed at the end and stray end tags are dropped.
/// </para>
/// <para>
/// It is meant for the output of a Markdown renderer, not as a general HTML sanitizer for rich documents: inline styles, classes and the other elements are removed. For
/// those, plug a full allow-list sanitizer (Ganss.Xss <c>HtmlSanitizer</c>) into <c>SanitizeMarkdownHtml</c> instead.
/// </para>
/// </remarks>
public static class MarkdownHtmlSanitizer
{
    private static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
    {
        "a", "abbr", "b", "blockquote", "br", "caption", "code", "dd", "del", "details", "div", "dl", "dt", "em", "figcaption", "figure",
        "h1", "h2", "h3", "h4", "h5", "h6", "hr", "i", "img", "input", "ins", "kbd", "li", "mark", "ol", "p", "pre", "q", "s", "samp", "small",
        "span", "strong", "sub", "summary", "sup", "table", "tbody", "td", "tfoot", "th", "thead", "tr", "u", "ul", "var",
    };

    private static readonly HashSet<string> Void = new(StringComparer.Ordinal) { "br", "hr", "img", "input" };

    private static readonly HashSet<string> DroppedWithContent = new(StringComparer.Ordinal)
    {
        "script", "style", "iframe", "frame", "frameset", "object", "embed", "applet", "svg", "math", "template", "noscript", "noembed", "noframes",
        "textarea", "select", "title", "xmp", "plaintext", "head",
    };

    private static readonly HashSet<string> Global = new(StringComparer.Ordinal) { "title", "lang", "dir" };

    /// <summary>Sanitizes the HTML a Markdown renderer produced, as described on <see cref="MarkdownHtmlSanitizer"/>.</summary>
    /// <param name="html">The HTML. <see langword="null"/> gives an empty string.</param>
    /// <returns>HTML with only the allowed elements and attributes, every text and value escaped again.</returns>
    public static string Sanitize(string? html)
    {
        if (string.IsNullOrEmpty(html)) return string.Empty;
        var output = new StringBuilder(html.Length);
        var open = new List<string>();
        var i = 0;
        while (i < html.Length)
        {
            var lt = html.IndexOf('<', i);
            if (lt < 0)
            {
                AppendText(output, html.AsSpan(i));
                break;
            }
            AppendText(output, html.AsSpan(i, lt - i));
            i = lt;

            if (Matches(html, i, "<!--"))
            {
                var end = html.IndexOf("-->", i + 4, StringComparison.Ordinal);
                i = end < 0 ? html.Length : end + 3;
                continue;
            }
            if (i + 1 < html.Length && html[i + 1] is '!' or '?')
            {
                // A doctype, a CDATA section or a processing instruction: dropped.
                var end = html.IndexOf('>', i + 2);
                i = end < 0 ? html.Length : end + 1;
                continue;
            }

            var closing = i + 1 < html.Length && html[i + 1] == '/';
            var nameStart = i + (closing ? 2 : 1);
            if (nameStart >= html.Length || !char.IsAsciiLetter(html[nameStart]))
            {
                // Not a tag: a "<" of the text, as the browser reads it.
                output.Append("&lt;");
                i++;
                continue;
            }

            var tag = ReadTag(html, nameStart, out var next);
            i = next;
            if (closing)
            {
                var index = open.LastIndexOf(tag.Name);
                if (index < 0) continue;
                for (var k = open.Count - 1; k >= index; k--) output.Append("</").Append(open[k]).Append('>');
                open.RemoveRange(index, open.Count - index);
                continue;
            }

            if (DroppedWithContent.Contains(tag.Name))
            {
                if (!tag.SelfClosing) i = SkipContent(html, i, tag.Name);
                continue;
            }
            if (!Allowed.Contains(tag.Name)) continue;

            WriteStart(output, tag);
            if (!Void.Contains(tag.Name) && !tag.SelfClosing) open.Add(tag.Name);
        }
        for (var k = open.Count - 1; k >= 0; k--) output.Append("</").Append(open[k]).Append('>');
        return output.ToString();
    }

    private readonly record struct Tag(string Name, List<(string Name, string? Value)> Attributes, bool SelfClosing);

    private static bool Matches(string html, int at, string text) => string.CompareOrdinal(html, at, text, 0, text.Length) == 0;

    // Reads a tag from its name to its ">", the way the HTML tokenizer splits names and attributes. Returns the index after the tag.
    private static Tag ReadTag(string html, int start, out int next)
    {
        var i = start;
        while (i < html.Length && !IsSpace(html[i]) && html[i] is not '/' and not '>') i++;
        var name = html[start..i].ToLowerInvariant();
        var attributes = new List<(string, string?)>();
        var selfClosing = false;
        while (i < html.Length)
        {
            while (i < html.Length && (IsSpace(html[i]) || html[i] == '/'))
            {
                selfClosing = html[i] == '/';
                i++;
            }
            if (i >= html.Length) break;
            if (html[i] == '>')
            {
                i++;
                break;
            }
            selfClosing = false;
            var nameStart = i;
            i++;
            while (i < html.Length && !IsSpace(html[i]) && html[i] is not '/' and not '>' and not '=') i++;
            var attribute = html[nameStart..i].ToLowerInvariant();
            while (i < html.Length && IsSpace(html[i])) i++;
            string? value = null;
            if (i < html.Length && html[i] == '=')
            {
                i++;
                while (i < html.Length && IsSpace(html[i])) i++;
                if (i < html.Length && html[i] is '"' or '\'')
                {
                    var quote = html[i];
                    var end = html.IndexOf(quote, i + 1);
                    if (end < 0) end = html.Length;
                    value = html[(i + 1)..end];
                    i = Math.Min(end + 1, html.Length);
                }
                else
                {
                    var valueStart = i;
                    while (i < html.Length && !IsSpace(html[i]) && html[i] != '>') i++;
                    value = html[valueStart..i];
                }
                value = WebUtility.HtmlDecode(value);
            }
            attributes.Add((attribute, value));
        }
        next = i;
        return new Tag(name, attributes, selfClosing);
    }

    // Skips the content of a dropped element up to its end tag, counting the same element nested in it. Without an end tag, the rest of the HTML goes.
    private static int SkipContent(string html, int i, string name)
    {
        var depth = 1;
        while (i < html.Length)
        {
            var lt = html.IndexOf('<', i);
            if (lt < 0) return html.Length;
            var closing = lt + 1 < html.Length && html[lt + 1] == '/';
            var nameStart = lt + (closing ? 2 : 1);
            if (string.Compare(html, nameStart, name, 0, name.Length, StringComparison.OrdinalIgnoreCase) == 0
                && (nameStart + name.Length >= html.Length || IsSpace(html[nameStart + name.Length]) || html[nameStart + name.Length] is '>' or '/'))
            {
                var end = html.IndexOf('>', nameStart);
                var after = end < 0 ? html.Length : end + 1;
                if (closing)
                {
                    depth--;
                    if (depth == 0) return after;
                }
                else if (end < 0 || html[end - 1] != '/')
                {
                    depth++;
                }
                i = after;
                continue;
            }
            i = lt + 1;
        }
        return html.Length;
    }

    private static void WriteStart(StringBuilder output, Tag tag)
    {
        output.Append('<').Append(tag.Name);
        var written = new HashSet<string>(StringComparer.Ordinal);
        var checkbox = false;
        foreach (var (name, raw) in tag.Attributes)
        {
            if (!written.Add(name)) continue;
            var value = Allow(tag.Name, name, raw);
            if (value is null) continue;
            if (tag.Name == "input" && name == "type") checkbox = value == "checkbox";
            output.Append(' ').Append(name);
            if (value.Length > 0 || raw is not null) output.Append("=\"").Append(Escape(value)).Append('"');
        }
        if (tag.Name == "input")
        {
            // A task list checkbox: never a text box, never editable.
            if (!checkbox) output.Append(" type=\"checkbox\"");
            if (!written.Contains("disabled")) output.Append(" disabled");
        }
        output.Append('>');
    }

    // The value of an attribute that may stay, or null. An empty string keeps a boolean attribute.
    private static string? Allow(string element, string name, string? value)
    {
        if (Global.Contains(name)) return value ?? "";
        switch (element, name)
        {
            case ("a", "href"):
                return FilePreviewService.SafeUrl(value, allowDataMedia: false, allowMailto: true);
            case ("img", "src"):
                return FilePreviewService.SafeUrl(value, allowDataMedia: true);
            case ("img", "alt"):
                return value ?? "";
            case ("img", "width" or "height"):
            case ("ol", "start"):
            case ("li", "value"):
            case ("td" or "th", "colspan" or "rowspan"):
                return IsNumber(value) ? value : null;
            case ("td" or "th", "align"):
                return value?.ToLowerInvariant() is "left" or "center" or "right" ? value.ToLowerInvariant() : null;
            case ("th", "scope"):
                return value?.ToLowerInvariant() is "col" or "row" or "colgroup" or "rowgroup" ? value.ToLowerInvariant() : null;
            case ("code" or "pre", "class"):
                return IsLanguageClass(value) ? value : null;
            case ("input", "type"):
                return value?.ToLowerInvariant() == "checkbox" ? "checkbox" : null;
            case ("input", "checked" or "disabled"):
                return "";
            case ("details", "open"):
                return "";
            case ("blockquote" or "q" or "del" or "ins", "cite"):
                return FilePreviewService.SafeUrl(value, allowDataMedia: false);
            default:
                return null;
        }
    }

    private static bool IsNumber(string? value) => value is { Length: > 0 and <= 6 } && value.All(char.IsAsciiDigit);

    private static bool IsLanguageClass(string? value)
    {
        if (value is null || value.Length > 64) return false;
        foreach (var part in value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!part.StartsWith("language-", StringComparison.Ordinal) || part.Length == "language-".Length) return false;
            foreach (var ch in part.AsSpan("language-".Length))
            {
                if (!char.IsAsciiLetterOrDigit(ch) && ch is not '-' and not '_' and not '+' and not '#' and not '.') return false;
            }
        }
        return value.Trim().Length > 0;
    }

    private static bool IsSpace(char ch) => ch is ' ' or '\t' or '\n' or '\r' or '\f';

    // Text between tags: "<" and ">" are escaped, an "&" stays only where it starts a character reference, and the rest is copied.
    private static void AppendText(StringBuilder output, ReadOnlySpan<char> text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            switch (ch)
            {
                case '<':
                    output.Append("&lt;");
                    break;
                case '>':
                    output.Append("&gt;");
                    break;
                case '&':
                    output.Append(IsReference(text[i..]) ? "&" : "&amp;");
                    break;
                default:
                    output.Append(ch);
                    break;
            }
        }
    }

    // "&amp;", "&#39;" or "&#x27;": a reference the browser decodes to text, which is safe to keep.
    private static bool IsReference(ReadOnlySpan<char> text)
    {
        var i = 1;
        if (i < text.Length && text[i] == '#')
        {
            i++;
            var hex = i < text.Length && text[i] is 'x' or 'X';
            if (hex) i++;
            var start = i;
            while (i < text.Length && (hex ? char.IsAsciiHexDigit(text[i]) : char.IsAsciiDigit(text[i]))) i++;
            return i > start && i - start <= 8 && i < text.Length && text[i] == ';';
        }
        var nameStart = i;
        while (i < text.Length && char.IsAsciiLetterOrDigit(text[i])) i++;
        return i > nameStart && i - nameStart <= 32 && i < text.Length && text[i] == ';';
    }

    private static string Escape(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var ch in value)
        {
            builder.Append(ch switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                '"' => "&quot;",
                '\'' => "&#39;",
                _ => ch.ToString(),
            });
        }
        return builder.ToString();
    }
}
