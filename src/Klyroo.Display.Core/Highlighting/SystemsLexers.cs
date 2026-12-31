namespace Klyroo.Display;

internal sealed class RustLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Keywords = new(
        "as async await break const continue crate dyn else enum extern false fn for if impl in let loop match mod move mut pub ref return " +
        "self Self static struct super trait true type unsafe use where while yield try macro_rules");

    private static readonly WordSet PrimitiveTypes = new(
        "bool char str i8 i16 i32 i64 i128 isize u8 u16 u32 u64 u128 usize f32 f64");

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (char.IsWhiteSpace(c)) return Whitespace();
        if (c == '/' && At(Pos + 1) == '/') return LineComment();
        if (c == '/' && At(Pos + 1) == '*') return NestedBlockComment();
        if (c == '#' && (At(Pos + 1) == '[' || (At(Pos + 1) == '!' && At(Pos + 2) == '[')))
        {
            Pos += At(Pos + 1) == '!' ? 3 : 2;
            return CodeTokenKind.Property;
        }
        if (TryRawString()) return CodeTokenKind.String;
        if (c == '"') return MultilineQuoted('"');
        if (c == 'b' && At(Pos + 1) == '"')
        {
            Pos++;
            return MultilineQuoted('"');
        }
        if (c == 'c' && At(Pos + 1) == '"')
        {
            Pos++;
            return MultilineQuoted('"');
        }
        if (c == 'b' && At(Pos + 1) == '\'')
        {
            Pos++;
            return CharLiteral();
        }
        if (c == '\'') return CharOrLifetime();
        if (char.IsAsciiDigit(c)) return Number();
        if (IsIdentStart(c)) return Word();
        return Punctuation();
    }

    private CodeTokenKind NestedBlockComment()
    {
        var i = Pos + 2;
        var depth = 1;
        while (i < End && depth > 0)
        {
            if (S[i] == '/' && At(i + 1) == '*')
            {
                depth++;
                i += 2;
            }
            else if (S[i] == '*' && At(i + 1) == '/')
            {
                depth--;
                i += 2;
            }
            else
            {
                i++;
            }
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.Comment;
    }

    // r"...", r#"..."#, br#"..."#, cr#"..."#
    private bool TryRawString()
    {
        var i = Pos;
        if (S[i] is 'b' or 'c' && At(i + 1) == 'r') i += 2;
        else if (S[i] == 'r') i++;
        else return false;

        var hashes = 0;
        while (At(i) == '#' && hashes < 32)
        {
            hashes++;
            i++;
        }
        if (At(i) != '"') return false;
        i++;

        while (i < End)
        {
            if (S[i] == '"')
            {
                var matched = 0;
                while (matched < hashes && At(i + 1 + matched) == '#') matched++;
                if (matched == hashes)
                {
                    Pos = i + 1 + hashes;
                    return true;
                }
            }
            i++;
        }
        Pos = End;
        return true;
    }

    private CodeTokenKind MultilineQuoted(char quote)
    {
        var i = Pos + 1;
        while (i < End)
        {
            var c = S[i];
            if (c == '\\')
            {
                i += 2;
                continue;
            }
            i++;
            if (c == quote) break;
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.String;
    }

    private CodeTokenKind CharLiteral()
    {
        var i = Pos + 1;
        if (At(i) == '\\') i += 2;
        else if (i < End) i++;
        while (i < End && S[i] != '\'' && S[i] != '\n' && i - Pos < 16) i++;
        if (At(i) == '\'') i++;
        Pos = Math.Min(i, End);
        return CodeTokenKind.String;
    }

    // Distinguishes 'a' / '\n' / '\x7f' / '\u{1F600}' from lifetimes like 'a or 'static.
    private CodeTokenKind CharOrLifetime()
    {
        if (At(Pos + 1) == '\\') return CharLiteral();
        if (At(Pos + 1) != '\0' && At(Pos + 1) != '\n' && At(Pos + 2) == '\'')
        {
            Pos += 3;
            return CodeTokenKind.String;
        }
        if (IsIdentStart(At(Pos + 1)))
        {
            Pos = IdentEnd(Pos + 1);
            return CodeTokenKind.Property;
        }
        return Punctuation();
    }

    private CodeTokenKind Word()
    {
        var start = Pos;
        Pos = IdentEnd(Pos);
        var word = Slice(start, Pos);
        if (At(Pos) == '!' && At(Pos + 1) != '=')
        {
            Pos++;
            return CodeTokenKind.Function;
        }
        if (Keywords.Contains(word)) return CodeTokenKind.Keyword;
        if (PrimitiveTypes.Contains(word)) return CodeTokenKind.Type;
        if (LastIsKeywordIn("fn")) return CodeTokenKind.Function;
        if (LastIsKeywordIn("struct", "enum", "trait", "type", "impl")) return CodeTokenKind.Type;
        if (At(SkipBlanks(Pos)) == '(') return CodeTokenKind.Function;
        return LooksLikeTypeName(word) ? CodeTokenKind.Type : CodeTokenKind.Plain;
    }
}

internal sealed class GoLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Keywords = new(
        "break case chan const continue default defer else fallthrough for func go goto if import interface map package range return select " +
        "struct switch type var true false iota nil");

    private static readonly WordSet BuiltinTypes = new(
        "any bool byte comparable complex64 complex128 error float32 float64 int int8 int16 int32 int64 rune string uint uint8 uint16 uint32 uint64 uintptr");

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (char.IsWhiteSpace(c)) return Whitespace();
        if (c == '/' && At(Pos + 1) == '/') return LineComment();
        if (c == '/' && At(Pos + 1) == '*') return BlockComment();
        if (c is '"' or '\'') return Quoted(c);
        if (c == '`')
        {
            var close = Slice(Pos + 1, End).IndexOf('`');
            Pos = close < 0 ? End : Pos + 1 + close + 1;
            return CodeTokenKind.String;
        }
        if (char.IsAsciiDigit(c) || (c == '.' && char.IsAsciiDigit(At(Pos + 1)))) return Number();
        if (IsIdentStart(c)) return Word();
        return Punctuation();
    }

    private CodeTokenKind Word()
    {
        var start = Pos;
        Pos = IdentEnd(Pos);
        var word = Slice(start, Pos);
        var isMember = HasLast && LastKind == CodeTokenKind.Punctuation && S[LastEnd - 1] == '.' && !(LastEnd - LastStart >= 2 && S[LastEnd - 2] == '.');
        var isCall = At(SkipBlanks(Pos)) == '(';
        if (isMember) return isCall ? CodeTokenKind.Function : CodeTokenKind.Property;
        if (Keywords.Contains(word)) return CodeTokenKind.Keyword;
        if (BuiltinTypes.Contains(word)) return CodeTokenKind.Type;
        if (LastIsKeywordIn("func")) return CodeTokenKind.Function;
        if (LastIsKeywordIn("type")) return CodeTokenKind.Type;
        if (isCall) return CodeTokenKind.Function;
        return LooksLikeTypeName(word) ? CodeTokenKind.Type : CodeTokenKind.Plain;
    }
}

internal sealed class JavaLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Keywords = new(
        "abstract assert boolean break byte case catch char class const continue default do double else enum exports extends final finally float " +
        "for goto if implements import instanceof int interface long module native new non-sealed open opens package permits private protected " +
        "provides public record requires return sealed short static strictfp super switch synchronized this throw throws to transient transitive " +
        "try uses var void volatile when while with yield true false null");

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (char.IsWhiteSpace(c)) return Whitespace();
        if (c == '/' && At(Pos + 1) == '/') return LineComment();
        if (c == '/' && At(Pos + 1) == '*') return BlockComment();
        if (c == '"' && At(Pos + 1) == '"' && At(Pos + 2) == '"') return TripleQuoted();
        if (c is '"' or '\'') return Quoted(c);
        if (c == '@' && IsIdentStart(At(Pos + 1)))
        {
            Pos = IdentEnd(Pos + 1);
            return CodeTokenKind.Property;
        }
        if (char.IsAsciiDigit(c) || (c == '.' && char.IsAsciiDigit(At(Pos + 1)))) return Number();
        if (IsIdentStart(c) || c == '$') return Word();
        return Punctuation();
    }

    private CodeTokenKind TripleQuoted()
    {
        var i = Pos + 3;
        while (i < End)
        {
            if (S[i] == '\\')
            {
                i += 2;
                continue;
            }
            if (S[i] == '"' && At(i + 1) == '"' && At(i + 2) == '"')
            {
                i += 3;
                break;
            }
            i++;
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.String;
    }

    private CodeTokenKind Word()
    {
        var start = Pos;
        Pos++;
        while (Pos < End && (IsIdentPart(S[Pos]) || S[Pos] == '$')) Pos++;
        var word = Slice(start, Pos);
        var isMember = HasLast && LastKind == CodeTokenKind.Punctuation && S[LastEnd - 1] == '.';
        var isCall = At(SkipBlanks(Pos)) == '(';
        if (isMember) return isCall ? CodeTokenKind.Function : CodeTokenKind.Plain;
        if (Keywords.Contains(word)) return CodeTokenKind.Keyword;
        if (LastIsKeywordIn("class", "interface", "enum", "record", "extends", "implements", "new")) return CodeTokenKind.Type;
        if (isCall) return CodeTokenKind.Function;
        return LooksLikeTypeName(word) ? CodeTokenKind.Type : CodeTokenKind.Plain;
    }
}

internal sealed class CCppLexer(string source, int start, int end, TokenWriter writer, bool cpp) : Lexer(source, start, end, writer)
{
    private static readonly WordSet CKeywords = new(
        "auto break case char const continue default do double else enum extern float for goto if inline int long register restrict return short " +
        "signed sizeof static struct switch typedef union unsigned void volatile while _Bool _Complex _Imaginary _Alignas _Alignof _Atomic " +
        "_Generic _Noreturn _Static_assert _Thread_local true false NULL nullptr");

    private static readonly WordSet CppKeywords = CKeywords.Union(
        "alignas alignof and and_eq asm bitand bitor bool catch class co_await co_return co_yield compl concept consteval constexpr constinit " +
        "const_cast decltype delete dynamic_cast explicit export friend mutable namespace new noexcept not not_eq operator or or_eq private " +
        "protected public reinterpret_cast requires static_assert static_cast template this thread_local throw try typeid typename using virtual " +
        "wchar_t char8_t char16_t char32_t xor xor_eq override final import module");

    private readonly WordSet _keywords = cpp ? CppKeywords : CKeywords;

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (char.IsWhiteSpace(c)) return Whitespace();
        if (c == '/' && At(Pos + 1) == '/') return LineComment();
        if (c == '/' && At(Pos + 1) == '*') return BlockComment();
        if (c == '#' && OnlyBlanksBefore(Pos)) return Preprocessor();
        if (cpp && TryRawString()) return CodeTokenKind.String;
        if (TryPrefixedString()) return CodeTokenKind.String;
        if (c is '"' or '\'') return Quoted(c);
        if (char.IsAsciiDigit(c) || (c == '.' && char.IsAsciiDigit(At(Pos + 1)))) return Number();
        if (IsIdentStart(c)) return Word();
        return Punctuation();
    }

    private CodeTokenKind Preprocessor()
    {
        var i = Pos + 1;
        while (i < End && S[i] is ' ' or '\t') i++;
        while (i < End && IsIdentPart(S[i])) i++;
        Pos = i;
        return CodeTokenKind.Keyword;
    }

    // C++ raw string literal: R"delim(...)delim", u8R"...", LR"..."
    private bool TryRawString()
    {
        var i = Pos;
        if (S[i] == 'u' && At(i + 1) == '8') i += 2;
        else if (S[i] is 'L' or 'u' or 'U') i++;
        if (At(i) != 'R' || At(i + 1) != '"') return false;
        i += 2;
        var delimStart = i;
        while (i < End && S[i] != '(' && S[i] != '\n' && i - delimStart <= 16) i++;
        if (At(i) != '(') return false;
        var close = ")" + S.Substring(delimStart, i - delimStart) + "\"";
        var from = i + 1;
        var index = from < End ? Slice(from, End).IndexOf(close, StringComparison.Ordinal) : -1;
        Pos = index < 0 ? End : from + index + close.Length;
        return true;
    }

    private bool TryPrefixedString()
    {
        var i = Pos;
        if (S[i] == 'u' && At(i + 1) == '8') i += 2;
        else if (S[i] is 'L' or 'u' or 'U') i++;
        else return false;
        if (At(i) is not ('"' or '\'')) return false;
        Pos = i;
        Quoted(S[i]);
        return true;
    }

    private CodeTokenKind Word()
    {
        var start = Pos;
        Pos = IdentEnd(Pos);
        var word = Slice(start, Pos);
        if (_keywords.Contains(word)) return CodeTokenKind.Keyword;
        if (LastIsKeywordIn("struct", "class", "enum", "union", "typename", "namespace", "using")) return CodeTokenKind.Type;
        if (At(SkipBlanks(Pos)) == '(') return CodeTokenKind.Function;
        if (word.EndsWith("_t", StringComparison.Ordinal) && word.Length > 2) return CodeTokenKind.Type;
        return LooksLikeTypeName(word) ? CodeTokenKind.Type : CodeTokenKind.Plain;
    }
}

internal sealed class KotlinLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Keywords = new(
        "abstract actual annotation as break by catch class companion const constructor continue crossinline data do dynamic else enum expect " +
        "external false final finally for fun get if import in infix init inline inner interface internal is lateinit noinline null object open " +
        "operator out override package private protected public reified return sealed set super suspend tailrec this throw true try typealias " +
        "typeof val var vararg when where while yield");

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (char.IsWhiteSpace(c)) return Whitespace();
        if (c == '/' && At(Pos + 1) == '/') return LineComment();
        if (c == '/' && At(Pos + 1) == '*') return NestedBlockComment();
        if (c == '"' && At(Pos + 1) == '"' && At(Pos + 2) == '"') return RawString();
        if (c is '"' or '\'') return Quoted(c);
        if (c == '@' && IsIdentStart(At(Pos + 1)))
        {
            Pos = IdentEnd(Pos + 1);
            return CodeTokenKind.Property;
        }
        if (char.IsAsciiDigit(c) || (c == '.' && char.IsAsciiDigit(At(Pos + 1)))) return Number();
        if (IsIdentStart(c)) return Word();
        return Punctuation();
    }

    private CodeTokenKind NestedBlockComment()
    {
        var i = Pos + 2;
        var depth = 1;
        while (i < End && depth > 0)
        {
            if (S[i] == '/' && At(i + 1) == '*')
            {
                depth++;
                i += 2;
            }
            else if (S[i] == '*' && At(i + 1) == '/')
            {
                depth--;
                i += 2;
            }
            else
            {
                i++;
            }
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.Comment;
    }

    private CodeTokenKind RawString()
    {
        var from = Pos + 3;
        var close = from < End ? Slice(from, End).IndexOf("\"\"\"", StringComparison.Ordinal) : -1;
        Pos = close < 0 ? End : from + close + 3;
        return CodeTokenKind.String;
    }

    private CodeTokenKind Word()
    {
        var start = Pos;
        Pos = IdentEnd(Pos);
        var word = Slice(start, Pos);
        var isMember = HasLast && LastKind == CodeTokenKind.Punctuation && S[LastEnd - 1] == '.';
        var isCall = At(SkipBlanks(Pos)) == '(';
        if (isMember) return isCall ? CodeTokenKind.Function : CodeTokenKind.Property;
        if (Keywords.Contains(word)) return CodeTokenKind.Keyword;
        if (LastIsKeywordIn("fun")) return CodeTokenKind.Function;
        if (LastIsKeywordIn("class", "interface", "object", "typealias")) return CodeTokenKind.Type;
        if (isCall) return CodeTokenKind.Function;
        return LooksLikeTypeName(word) ? CodeTokenKind.Type : CodeTokenKind.Plain;
    }
}

internal sealed class SwiftLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Keywords = new(
        "actor any as associatedtype async await break case catch class continue default defer deinit do else enum extension fallthrough false " +
        "fileprivate final for func get guard if import in indirect infix init inout internal is isolated lazy let mutating nil nonisolated " +
        "nonmutating open operator optional override postfix prefix private protocol public repeat required rethrows return self Self set some " +
        "static struct subscript super switch throw throws true try typealias unowned var weak where while willSet didSet");

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (char.IsWhiteSpace(c)) return Whitespace();
        if (c == '/' && At(Pos + 1) == '/') return LineComment();
        if (c == '/' && At(Pos + 1) == '*') return NestedBlockComment();
        if (c == '#' && TryRawString()) return CodeTokenKind.String;
        if (c == '#' && IsIdentStart(At(Pos + 1)))
        {
            Pos = IdentEnd(Pos + 1);
            return CodeTokenKind.Keyword;
        }
        if (c == '@' && IsIdentStart(At(Pos + 1)))
        {
            Pos = IdentEnd(Pos + 1);
            return CodeTokenKind.Property;
        }
        if (c == '"' && At(Pos + 1) == '"' && At(Pos + 2) == '"') return TripleQuoted();
        if (c == '"') return Quoted('"');
        if (char.IsAsciiDigit(c) || (c == '.' && char.IsAsciiDigit(At(Pos + 1)))) return Number();
        if (IsIdentStart(c)) return Word();
        return Punctuation();
    }

    private CodeTokenKind NestedBlockComment()
    {
        var i = Pos + 2;
        var depth = 1;
        while (i < End && depth > 0)
        {
            if (S[i] == '/' && At(i + 1) == '*')
            {
                depth++;
                i += 2;
            }
            else if (S[i] == '*' && At(i + 1) == '/')
            {
                depth--;
                i += 2;
            }
            else
            {
                i++;
            }
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.Comment;
    }

    private bool TryRawString()
    {
        var i = Pos;
        var hashes = 0;
        while (At(i) == '#' && hashes < 16)
        {
            hashes++;
            i++;
        }
        if (At(i) != '"') return false;
        var triple = At(i + 1) == '"' && At(i + 2) == '"';
        var close = (triple ? "\"\"\"" : "\"") + new string('#', hashes);
        var from = i + (triple ? 3 : 1);
        var index = from < End ? Slice(from, End).IndexOf(close, StringComparison.Ordinal) : -1;
        Pos = index < 0 ? End : from + index + close.Length;
        return true;
    }

    private CodeTokenKind TripleQuoted()
    {
        var i = Pos + 3;
        while (i < End)
        {
            if (S[i] == '\\')
            {
                i += 2;
                continue;
            }
            if (S[i] == '"' && At(i + 1) == '"' && At(i + 2) == '"')
            {
                i += 3;
                break;
            }
            i++;
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.String;
    }

    private CodeTokenKind Word()
    {
        var start = Pos;
        Pos = IdentEnd(Pos);
        var word = Slice(start, Pos);
        var isMember = HasLast && LastKind == CodeTokenKind.Punctuation && S[LastEnd - 1] == '.';
        var isCall = At(SkipBlanks(Pos)) == '(';
        if (isMember) return isCall ? CodeTokenKind.Function : CodeTokenKind.Property;
        if (Keywords.Contains(word)) return CodeTokenKind.Keyword;
        if (LastIsKeywordIn("func")) return CodeTokenKind.Function;
        if (LastIsKeywordIn("struct", "class", "enum", "protocol", "actor", "extension", "typealias")) return CodeTokenKind.Type;
        if (isCall) return CodeTokenKind.Function;
        return LooksLikeTypeName(word) ? CodeTokenKind.Type : CodeTokenKind.Plain;
    }
}
