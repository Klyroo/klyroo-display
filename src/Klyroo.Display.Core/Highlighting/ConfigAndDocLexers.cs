namespace Klyroo.Display;

internal sealed class TomlLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Constants = new("true false inf nan +inf -inf +nan -nan");

    private int _inlineDepth;
    private bool _inTableHeader;
    private bool _afterEquals;

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (c == '\n')
        {
            Pos++;
            _inTableHeader = false;
            if (_inlineDepth == 0) _afterEquals = false;
            return CodeTokenKind.Plain;
        }
        if (c is ' ' or '\t' or '\r')
        {
            Pos = SkipBlanks(Pos);
            while (At(Pos) == '\r' && At(Pos + 1) != '\n') Pos++;
            return CodeTokenKind.Plain;
        }
        if (c == '#') return LineComment();
        if (c == '[' && !_afterEquals && _inlineDepth == 0 && OnlyBlanksBefore(Pos))
        {
            _inTableHeader = true;
            Pos++;
            if (At(Pos) == '[') Pos++;
            return CodeTokenKind.Punctuation;
        }
        if (c == ']' && _inTableHeader)
        {
            Pos++;
            if (At(Pos) == ']') Pos++;
            _inTableHeader = false;
            return CodeTokenKind.Punctuation;
        }
        if (c is '[' or '{')
        {
            _inlineDepth++;
            return Punctuation();
        }
        if (c is ']' or '}')
        {
            if (_inlineDepth > 0) _inlineDepth--;
            return Punctuation();
        }
        if (c == '=')
        {
            _afterEquals = true;
            return Punctuation();
        }
        if (c is ',' or '.') return Punctuation();
        if (c == '"' && At(Pos + 1) == '"' && At(Pos + 2) == '"') return TripleString('"', escapes: true);
        if (c == '\'' && At(Pos + 1) == '\'' && At(Pos + 2) == '\'') return TripleString('\'', escapes: false);
        if (c == '"')
        {
            Quoted('"');
            return _inTableHeader ? CodeTokenKind.Tag : (!_afterEquals && IsFollowedByKeySeparator(Pos)) ? CodeTokenKind.Property : CodeTokenKind.String;
        }
        if (c == '\'')
        {
            Quoted('\'', backslashEscapes: false);
            return _inTableHeader ? CodeTokenKind.Tag : (!_afterEquals && IsFollowedByKeySeparator(Pos)) ? CodeTokenKind.Property : CodeTokenKind.String;
        }
        if (_inTableHeader)
        {
            var i = Pos;
            while (i < End && (IsBareKeyChar(S[i]) || S[i] == '.')) i++;
            Pos = Math.Max(i, Pos + 1);
            return CodeTokenKind.Tag;
        }
        if (!_afterEquals && IsBareKeyChar(c))
        {
            var i = Pos;
            while (i < End && IsBareKeyChar(S[i])) i++;
            if (IsFollowedByKeySeparator(i))
            {
                Pos = i;
                return CodeTokenKind.Property;
            }
        }
        if (char.IsAsciiDigit(c) || (c is '+' or '-' && char.IsAsciiDigit(At(Pos + 1)))) return TomlNumberOrDate();
        if (IsBareKeyChar(c) || c is '+' or '-')
        {
            var from = Pos;
            var i = Pos;
            while (i < End && (IsBareKeyChar(S[i]) || S[i] is '+' or '-')) i++;
            Pos = Math.Max(i, Pos + 1);
            var word = Slice(from, Pos);
            if (_inlineDepth > 0 && IsFollowedByKeySeparator(Pos)) return CodeTokenKind.Property;
            return Constants.Contains(word) ? CodeTokenKind.Keyword : CodeTokenKind.Plain;
        }
        return Punctuation();
    }

    private static bool IsBareKeyChar(char c) => char.IsAsciiLetterOrDigit(c) || c is '_' or '-';

    private bool IsFollowedByKeySeparator(int index)
    {
        var next = SkipBlanks(index);
        return At(next) is '=' or '.';
    }

    private CodeTokenKind TripleString(char quote, bool escapes)
    {
        var i = Pos + 3;
        while (i < End)
        {
            if (escapes && S[i] == '\\')
            {
                i += 2;
                continue;
            }
            if (S[i] == quote && At(i + 1) == quote && At(i + 2) == quote)
            {
                i += 3;
                break;
            }
            i++;
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.String;
    }

    // Numbers (0x, 0o, 0b, 1_000, 1.5e-3) and RFC 3339 dates/times (2026-03-15T10:30:00Z).
    private CodeTokenKind TomlNumberOrDate()
    {
        var i = Pos;
        if (S[i] is '+' or '-') i++;
        while (i < End && (char.IsAsciiHexDigit(S[i]) || S[i] is '_' or '.' or '-' or ':' or 'T' or 't' or 'Z' or 'z' or '+' or 'x' or 'X' or 'o' or 'O' or 'b' or 'B'))
        {
            i++;
        }
        Pos = Math.Max(i, Pos + 1);
        return CodeTokenKind.Number;
    }
}

internal sealed class PowerShellLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Keywords = new(
        "begin break catch class continue data do dynamicparam else elseif end enum exit filter finally for foreach from function hidden if in " +
        "param process return static switch throw trap try until using var while workflow true false null",
        ignoreCase: true);

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (char.IsWhiteSpace(c)) return Whitespace();
        if (c == '<' && At(Pos + 1) == '#') return BlockComment("#>", 2);
        if (c == '#') return LineComment();
        if (c == '@' && At(Pos + 1) is '"' or '\'' && At(SkipBlanks(Pos + 2)) is '\n' or '\r') return HereString(At(Pos + 1));
        if (c == '"') return DoubleQuoted();
        if (c == '\'') return SingleQuoted();
        if (c == '$') return Variable();
        if (c == '[' && IsIdentStart(At(Pos + 1))) return TypeLiteral();
        if (c == '-' && char.IsAsciiLetter(At(Pos + 1)) && (Pos == 0 || char.IsWhiteSpace(S[Pos - 1]) || S[Pos - 1] is '(' or '['))
        {
            var i = Pos + 1;
            while (i < End && (IsIdentPart(S[i]) || S[i] == '-')) i++;
            Pos = i;
            return CodeTokenKind.Property;
        }
        if (char.IsAsciiDigit(c)) return Number();
        if (IsIdentStart(c)) return Word();
        return Punctuation();
    }

    private CodeTokenKind HereString(char quote)
    {
        var lineStart = LineEnd(Pos) + 1;
        while (lineStart < End)
        {
            var lineEnd = LineEnd(lineStart);
            if (At(lineStart) == quote && At(lineStart + 1) == '@')
            {
                Pos = Math.Min(lineStart + 2, End);
                return CodeTokenKind.String;
            }
            lineStart = lineEnd + 1;
        }
        Pos = End;
        return CodeTokenKind.String;
    }

    private CodeTokenKind DoubleQuoted()
    {
        var i = Pos + 1;
        while (i < End)
        {
            var ch = S[i];
            if (ch == '`')
            {
                i += 2;
                continue;
            }
            i++;
            if (ch == '"') break;
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.String;
    }

    private CodeTokenKind SingleQuoted()
    {
        var i = Pos + 1;
        while (i < End)
        {
            if (S[i] == '\'')
            {
                if (At(i + 1) == '\'')
                {
                    i += 2;
                    continue;
                }
                i++;
                break;
            }
            i++;
        }
        Pos = Math.Min(i, End);
        return CodeTokenKind.String;
    }

    private CodeTokenKind Variable()
    {
        if (At(Pos + 1) == '{')
        {
            var close = Slice(Pos + 2, End).IndexOf('}');
            Pos = close < 0 ? End : Pos + 2 + close + 1;
            return CodeTokenKind.Property;
        }
        var i = Pos + 1;
        if (At(i) is '?' or '^' or '$')
        {
            Pos = i + 1;
            return CodeTokenKind.Property;
        }
        while (i < End && (IsIdentPart(S[i]) || S[i] == ':')) i++;
        if (i == Pos + 1) return Punctuation();
        var name = Slice(Pos + 1, i);
        Pos = i;
        return name.Equals("true", StringComparison.OrdinalIgnoreCase)
            || name.Equals("false", StringComparison.OrdinalIgnoreCase)
            || name.Equals("null", StringComparison.OrdinalIgnoreCase)
            ? CodeTokenKind.Keyword
            : CodeTokenKind.Property;
    }

    private CodeTokenKind TypeLiteral()
    {
        var i = Pos + 1;
        while (i < End && (IsIdentPart(S[i]) || S[i] is '.' or '[' or ']' or ','))
        {
            if (S[i] == ']' && At(i + 1) != '[')
            {
                Pos = i + 1;
                return CodeTokenKind.Type;
            }
            i++;
        }
        return Punctuation();
    }

    private CodeTokenKind Word()
    {
        var start = Pos;
        var i = Pos;
        var hasDash = false;
        while (i < End && (IsIdentPart(S[i]) || (S[i] == '-' && char.IsAsciiLetter(At(i + 1)))))
        {
            if (S[i] == '-') hasDash = true;
            i++;
        }
        Pos = i;
        var word = Slice(start, Pos);
        if (Keywords.Contains(word)) return CodeTokenKind.Keyword;
        if (hasDash || LastIsKeywordIn("function", "filter") || At(SkipBlanks(Pos)) == '(') return CodeTokenKind.Function;
        return CodeTokenKind.Plain;
    }
}

internal sealed class DockerfileLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Instructions = new(
        "ADD ARG CMD COPY ENTRYPOINT ENV EXPOSE FROM HEALTHCHECK LABEL MAINTAINER ONBUILD RUN SHELL STOPSIGNAL USER VOLUME WORKDIR",
        ignoreCase: true);

    private bool _atInstruction = true;

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (c == '\n')
        {
            Pos++;
            _atInstruction = true;
            return CodeTokenKind.Plain;
        }
        if (c is ' ' or '\t' or '\r')
        {
            Pos = SkipBlanks(Pos);
            while (At(Pos) == '\r' && At(Pos + 1) != '\n') Pos++;
            return CodeTokenKind.Plain;
        }
        if (c == '\\' && At(Pos + 1) is '\n' or '\r')
        {
            Pos += At(Pos + 1) == '\r' && At(Pos + 2) == '\n' ? 3 : 2;
            return CodeTokenKind.Punctuation;
        }
        if (c == '#' && OnlyBlanksBefore(Pos)) return LineComment();
        if (c is '"' or '\'')
        {
            _atInstruction = false;
            return Quoted(c);
        }
        if (c == '$')
        {
            _atInstruction = false;
            if (At(Pos + 1) == '{')
            {
                var close = Slice(Pos + 2, End).IndexOf('}');
                Pos = close < 0 ? End : Pos + 2 + close + 1;
                return CodeTokenKind.Property;
            }
            if (IsIdentStart(At(Pos + 1)))
            {
                Pos = IdentEnd(Pos + 1);
                return CodeTokenKind.Property;
            }
            return Punctuation();
        }
        if (c == '-' && At(Pos + 1) == '-' && char.IsAsciiLetter(At(Pos + 2)))
        {
            _atInstruction = false;
            var i = Pos + 2;
            while (i < End && (IsIdentPart(S[i]) || S[i] == '-')) i++;
            Pos = i;
            return CodeTokenKind.Property;
        }
        if (IsIdentStart(c))
        {
            var from = Pos;
            Pos = IdentEnd(Pos);
            var word = Slice(from, Pos);
            var wasInstruction = _atInstruction;
            _atInstruction = false;
            if (wasInstruction && Instructions.Contains(word)) return CodeTokenKind.Keyword;
            if (word.Equals("AS", StringComparison.OrdinalIgnoreCase)) return CodeTokenKind.Keyword;
            if (At(Pos) == '=') return CodeTokenKind.Property;
            return CodeTokenKind.Plain;
        }
        if (char.IsAsciiDigit(c))
        {
            _atInstruction = false;
            return Number();
        }
        _atInstruction = false;
        return Punctuation();
    }
}

internal sealed class DiffLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    protected override CodeTokenKind Next()
    {
        var lineEnd = LineEnd(Pos);
        var nextPos = lineEnd < End ? lineEnd + 1 : End;
        var line = Slice(Pos, lineEnd);

        CodeTokenKind kind;
        if (line.StartsWith("diff ", StringComparison.Ordinal)
            || line.StartsWith("index ", StringComparison.Ordinal)
            || line.StartsWith("--- ", StringComparison.Ordinal)
            || line.StartsWith("+++ ", StringComparison.Ordinal)
            || line.StartsWith("new file ", StringComparison.Ordinal)
            || line.StartsWith("deleted file ", StringComparison.Ordinal)
            || line.StartsWith("rename ", StringComparison.Ordinal)
            || line.StartsWith("Binary files ", StringComparison.Ordinal))
        {
            kind = CodeTokenKind.Keyword;
        }
        else if (line.StartsWith("@@", StringComparison.Ordinal))
        {
            var second = line.Length > 2 ? line[2..].IndexOf("@@", StringComparison.Ordinal) : -1;
            if (second >= 0)
            {
                var headerEnd = Pos + 2 + second + 2;
                W.Emit(CodeTokenKind.Type, Pos, headerEnd);
                if (headerEnd < lineEnd) W.Emit(CodeTokenKind.Comment, headerEnd, lineEnd);
                if (lineEnd < nextPos) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
                Pos = nextPos;
                return AlreadyEmitted;
            }
            kind = CodeTokenKind.Type;
        }
        else if (line.Length > 0 && line[0] == '+')
        {
            kind = CodeTokenKind.String;
        }
        else if (line.Length > 0 && line[0] == '-')
        {
            kind = CodeTokenKind.Tag;
        }
        else
        {
            kind = CodeTokenKind.Plain;
        }

        if (lineEnd > Pos) W.Emit(kind, Pos, lineEnd);
        if (lineEnd < nextPos) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
        Pos = nextPos;
        return AlreadyEmitted;
    }
}

internal sealed class MarkdownLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private char _fenceChar;
    private int _fenceLen;

    protected override CodeTokenKind Next()
    {
        var atLineStart = Pos == 0 || S[Pos - 1] == '\n';
        if (_fenceLen > 0)
        {
            return InFencedBlock(atLineStart);
        }

        if (atLineStart)
        {
            var indent = SkipBlanks(Pos);
            var ch = At(indent);

            // Fenced code block (``` or ~~~)
            if (ch is '`' or '~')
            {
                var len = 0;
                while (At(indent + len) == ch) len++;
                if (len >= 3)
                {
                    var lineEnd = LineEnd(indent + len);
                    if (indent > Pos) W.Emit(CodeTokenKind.Plain, Pos, indent);
                    W.Emit(CodeTokenKind.Punctuation, indent, indent + len);
                    if (lineEnd > indent + len) W.Emit(CodeTokenKind.Type, indent + len, lineEnd);
                    _fenceChar = ch;
                    _fenceLen = len;
                    Pos = lineEnd < End ? lineEnd + 1 : End;
                    return AlreadyEmitted;
                }
            }

            // ATX heading (# ...)
            if (ch == '#')
            {
                var hashes = 0;
                while (At(indent + hashes) == '#' && hashes <= 6) hashes++;
                if (hashes is >= 1 and <= 6 && At(indent + hashes) is ' ' or '\t' or '\n' or '\r' or '\0')
                {
                    var lineEnd = LineEnd(indent);
                    if (indent > Pos) W.Emit(CodeTokenKind.Plain, Pos, indent);
                    W.Emit(CodeTokenKind.Keyword, indent, lineEnd);
                    Pos = lineEnd;
                    return AlreadyEmitted;
                }
            }

            // Blockquote marker (> )
            if (ch == '>')
            {
                if (indent > Pos) W.Emit(CodeTokenKind.Plain, Pos, indent);
                W.Emit(CodeTokenKind.Punctuation, indent, indent + 1);
                Pos = indent + 1;
                return AlreadyEmitted;
            }

            // Unordered list marker (- , * , + )
            if (ch is '-' or '*' or '+' && At(indent + 1) is ' ' or '\t')
            {
                if (indent > Pos) W.Emit(CodeTokenKind.Plain, Pos, indent);
                W.Emit(CodeTokenKind.Punctuation, indent, indent + 1);
                Pos = indent + 1;
                return AlreadyEmitted;
            }

            // Ordered list marker (1. )
            if (char.IsAsciiDigit(ch))
            {
                var d = indent;
                while (d < End && char.IsAsciiDigit(S[d])) d++;
                if (d > indent && At(d) is '.' or ')' && At(d + 1) is ' ' or '\t')
                {
                    if (indent > Pos) W.Emit(CodeTokenKind.Plain, Pos, indent);
                    W.Emit(CodeTokenKind.Number, indent, d);
                    W.Emit(CodeTokenKind.Punctuation, d, d + 1);
                    Pos = d + 1;
                    return AlreadyEmitted;
                }
            }
        }

        var c = S[Pos];
        if (c == '\n')
        {
            Pos++;
            return CodeTokenKind.Plain;
        }
        if (c == '`') return InlineCode();
        if (c == '[' || (c == '!' && At(Pos + 1) == '['))
        {
            if (TryLink()) return AlreadyEmitted;
        }
        if ((c == '*' || c == '_') && TryEmphasis(c)) return AlreadyEmitted;

        var i = Pos + 1;
        while (i < End && S[i] is not ('\n' or '`' or '[' or '!' or '*' or '_')) i++;
        Pos = i;
        return CodeTokenKind.Plain;
    }

    private CodeTokenKind InFencedBlock(bool atLineStart)
    {
        var lineEnd = LineEnd(Pos);
        var nextPos = lineEnd < End ? lineEnd + 1 : End;
        if (atLineStart)
        {
            var indent = SkipBlanks(Pos);
            var len = 0;
            while (At(indent + len) == _fenceChar) len++;
            if (len >= _fenceLen && SkipBlanks(indent + len) >= lineEnd - (At(lineEnd - 1) == '\r' ? 1 : 0))
            {
                _fenceLen = 0;
                if (indent > Pos) W.Emit(CodeTokenKind.Plain, Pos, indent);
                W.Emit(CodeTokenKind.Punctuation, indent, indent + len);
                if (nextPos > indent + len) W.Emit(CodeTokenKind.Plain, indent + len, nextPos);
                Pos = nextPos;
                return AlreadyEmitted;
            }
        }
        W.Emit(CodeTokenKind.String, Pos, lineEnd);
        if (nextPos > lineEnd) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
        Pos = nextPos;
        return AlreadyEmitted;
    }

    private CodeTokenKind InlineCode()
    {
        var ticks = 0;
        while (At(Pos + ticks) == '`') ticks++;
        var lineEnd = LineEnd(Pos + ticks);
        var i = Pos + ticks;
        while (i < lineEnd)
        {
            if (S[i] == '`')
            {
                var run = 0;
                while (i + run < lineEnd && S[i + run] == '`') run++;
                if (run == ticks)
                {
                    Pos = i + run;
                    return CodeTokenKind.String;
                }
                i += run;
            }
            else
            {
                i++;
            }
        }
        Pos += ticks;
        return CodeTokenKind.Punctuation;
    }

    private bool TryLink()
    {
        var start = Pos;
        var openBracket = S[start] == '!' ? start + 1 : start;
        var lineEnd = LineEnd(openBracket);
        var closeBracket = Slice(openBracket + 1, lineEnd).IndexOf(']');
        if (closeBracket < 0) return false;
        closeBracket += openBracket + 1;
        if (At(closeBracket + 1) != '(') return false;
        var closeParen = Slice(closeBracket + 2, lineEnd).IndexOf(')');
        if (closeParen < 0) return false;
        closeParen += closeBracket + 2;

        W.Emit(CodeTokenKind.Punctuation, start, openBracket + 1);
        if (closeBracket > openBracket + 1) W.Emit(CodeTokenKind.Plain, openBracket + 1, closeBracket);
        W.Emit(CodeTokenKind.Punctuation, closeBracket, closeBracket + 2);
        if (closeParen > closeBracket + 2) W.Emit(CodeTokenKind.Property, closeBracket + 2, closeParen);
        W.Emit(CodeTokenKind.Punctuation, closeParen, closeParen + 1);
        Pos = closeParen + 1;
        return true;
    }

    private bool TryEmphasis(char marker)
    {
        var count = At(Pos + 1) == marker ? 2 : 1;
        if (At(Pos + count) is ' ' or '\t' or '\n' or '\r' or '\0' || At(Pos + count) == marker) return false;
        var lineEnd = LineEnd(Pos + count);
        var i = Pos + count;
        while (i < lineEnd)
        {
            if (S[i] == marker && (count == 1 || At(i + 1) == marker) && S[i - 1] is not (' ' or '\t'))
            {
                W.Emit(CodeTokenKind.Punctuation, Pos, Pos + count);
                W.Emit(count == 2 ? CodeTokenKind.Keyword : CodeTokenKind.Type, Pos + count, i);
                W.Emit(CodeTokenKind.Punctuation, i, i + count);
                Pos = i + count;
                return true;
            }
            i++;
        }
        return false;
    }
}

internal sealed class GraphQLLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Keywords = new(
        "query mutation subscription fragment on type interface union enum input scalar extend schema directive repeatable implements true false null");

    private static readonly WordSet Scalars = new("Int Float String Boolean ID");

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (char.IsWhiteSpace(c)) return Whitespace();
        if (c == '#') return LineComment();
        if (c == '"' && At(Pos + 1) == '"' && At(Pos + 2) == '"') return BlockString();
        if (c == '"') return Quoted('"');
        if (c is '@' or '$' && IsIdentStart(At(Pos + 1)))
        {
            Pos = IdentEnd(Pos + 1);
            return CodeTokenKind.Property;
        }
        if (char.IsAsciiDigit(c) || (c == '-' && char.IsAsciiDigit(At(Pos + 1))))
        {
            if (c == '-') Pos++;
            return Number();
        }
        if (IsIdentStart(c)) return Word();
        return Punctuation();
    }

    private CodeTokenKind BlockString()
    {
        var i = Pos + 3;
        while (i < End)
        {
            if (S[i] == '\\' && At(i + 1) == '"' && At(i + 2) == '"' && At(i + 3) == '"')
            {
                i += 4;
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
        if (Keywords.Contains(word)) return CodeTokenKind.Keyword;
        if (Scalars.Contains(word)) return CodeTokenKind.Type;
        if (LastIsKeywordIn("type", "interface", "union", "enum", "input", "scalar", "on")) return CodeTokenKind.Type;
        if (At(SkipBlanks(Pos)) == ':') return CodeTokenKind.Property;
        return LooksLikeTypeName(word) ? CodeTokenKind.Type : CodeTokenKind.Plain;
    }
}

internal sealed class IniLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Booleans = new("true false yes no on off", ignoreCase: true);

    private bool _inValue;

    protected override CodeTokenKind Next()
    {
        var c = S[Pos];
        if (c == '\n')
        {
            Pos++;
            _inValue = false;
            return CodeTokenKind.Plain;
        }
        if (c is ' ' or '\t' or '\r')
        {
            Pos = SkipBlanks(Pos);
            while (At(Pos) == '\r' && At(Pos + 1) != '\n') Pos++;
            return CodeTokenKind.Plain;
        }
        if (c is '#' or ';' && (OnlyBlanksBefore(Pos) || (_inValue && Pos > 0 && S[Pos - 1] is ' ' or '\t'))) return LineComment();
        if (c == '[' && !_inValue && OnlyBlanksBefore(Pos))
        {
            var lineEnd = LineEnd(Pos);
            var close = Slice(Pos + 1, lineEnd).IndexOf(']');
            if (close >= 0)
            {
                close += Pos + 1;
                W.Emit(CodeTokenKind.Punctuation, Pos, Pos + 1);
                if (close > Pos + 1) W.Emit(CodeTokenKind.Tag, Pos + 1, close);
                W.Emit(CodeTokenKind.Punctuation, close, close + 1);
                Pos = close + 1;
                return AlreadyEmitted;
            }
            return Punctuation();
        }
        if (!_inValue)
        {
            var lineEnd = LineEnd(Pos);
            var sep = -1;
            for (var i = Pos; i < lineEnd; i++)
            {
                if (S[i] is '=' or ':')
                {
                    sep = i;
                    break;
                }
            }
            if (sep > Pos)
            {
                var keyEnd = sep;
                while (keyEnd > Pos && S[keyEnd - 1] is ' ' or '\t') keyEnd--;
                W.Emit(CodeTokenKind.Property, Pos, keyEnd);
                if (sep > keyEnd) W.Emit(CodeTokenKind.Plain, keyEnd, sep);
                W.Emit(CodeTokenKind.Punctuation, sep, sep + 1);
                Pos = sep + 1;
                _inValue = true;
                return AlreadyEmitted;
            }
        }
        if (c is '"' or '\'') return Quoted(c);
        var valEnd = LineEnd(Pos);
        var commentAt = valEnd;
        for (var i = Pos + 1; i < valEnd; i++)
        {
            if (S[i] is '#' or ';' && S[i - 1] is ' ' or '\t')
            {
                commentAt = i;
                break;
            }
        }
        var trimmedEnd = commentAt;
        while (trimmedEnd > Pos && S[trimmedEnd - 1] is ' ' or '\t' or '\r') trimmedEnd--;
        var val = Slice(Pos, trimmedEnd);
        Pos = Math.Max(trimmedEnd, Pos + 1);
        if (Booleans.Contains(val)) return CodeTokenKind.Keyword;
        if (IsNumeric(val)) return CodeTokenKind.Number;
        return _inValue ? CodeTokenKind.String : CodeTokenKind.Plain;
    }

    private static bool IsNumeric(ReadOnlySpan<char> value)
    {
        if (value.Length == 0) return false;
        var i = value[0] is '+' or '-' ? 1 : 0;
        var digits = 0;
        var dot = false;
        for (; i < value.Length; i++)
        {
            if (char.IsAsciiDigit(value[i])) digits++;
            else if (value[i] == '.' && !dot) dot = true;
            else return false;
        }
        return digits > 0;
    }
}

internal sealed class HttpLexer(string source, int start, int end, TokenWriter writer) : Lexer(source, start, end, writer)
{
    private static readonly WordSet Methods = new("GET POST PUT PATCH DELETE HEAD OPTIONS TRACE CONNECT");

    private bool _inHeaders;
    private bool _inBody;

    protected override CodeTokenKind Next()
    {
        var lineEnd = LineEnd(Pos);
        var nextPos = lineEnd < End ? lineEnd + 1 : End;
        var line = Slice(Pos, lineEnd).TrimEnd('\r');

        // Request separator (### ...) in .http / REST Client files resets state for the next request.
        if (line.StartsWith("###", StringComparison.Ordinal))
        {
            _inHeaders = false;
            _inBody = false;
            W.Emit(CodeTokenKind.Comment, Pos, lineEnd);
            if (nextPos > lineEnd) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
            Pos = nextPos;
            return AlreadyEmitted;
        }

        if (_inBody)
        {
            // Scan ahead until the next "###" request separator or end of input, and delegate JSON/XML bodies.
            var bodyEnd = FindBodyEnd(Pos);
            var firstNonWs = SkipWhitespace(Pos);
            if (firstNonWs < bodyEnd)
            {
                var lead = S[firstNonWs];
                if (lead is '{' or '[')
                {
                    new JsonLexer(S, Pos, bodyEnd, W).Run();
                    Pos = bodyEnd;
                    return AlreadyEmitted;
                }
                if (lead == '<')
                {
                    new MarkupLexer(S, Pos, bodyEnd, W, html: false).Run();
                    Pos = bodyEnd;
                    return AlreadyEmitted;
                }
            }
            W.Emit(CodeTokenKind.Plain, Pos, bodyEnd);
            Pos = bodyEnd;
            return AlreadyEmitted;
        }

        if (line.IsEmpty || line.IsWhiteSpace())
        {
            if (_inHeaders)
            {
                _inHeaders = false;
                _inBody = true;
            }
            W.Emit(CodeTokenKind.Plain, Pos, nextPos);
            Pos = nextPos;
            return AlreadyEmitted;
        }

        if (!_inHeaders && (line.StartsWith('#') || line.StartsWith("//", StringComparison.Ordinal)))
        {
            W.Emit(CodeTokenKind.Comment, Pos, lineEnd);
            if (nextPos > lineEnd) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
            Pos = nextPos;
            return AlreadyEmitted;
        }

        // Variable declaration in .http files: @host = https://...
        if (!_inHeaders && line[0] == '@' && line.IndexOf('=') is > 1 and var eq)
        {
            W.Emit(CodeTokenKind.Property, Pos, Pos + eq);
            W.Emit(CodeTokenKind.Punctuation, Pos + eq, Pos + eq + 1);
            if (Pos + eq + 1 < lineEnd) W.Emit(CodeTokenKind.String, Pos + eq + 1, lineEnd);
            if (nextPos > lineEnd) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
            Pos = nextPos;
            return AlreadyEmitted;
        }

        if (!_inHeaders)
        {
            // Response line: HTTP/1.1 200 OK
            if (line.StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase))
            {
                EmitStatusLine(line, lineEnd, nextPos);
                _inHeaders = true;
                return AlreadyEmitted;
            }

            // Request line: GET https://api.example.com/items HTTP/1.1
            var sp1 = line.IndexOf(' ');
            if (sp1 > 0 && Methods.Contains(line[..sp1]))
            {
                EmitRequestLine(line, sp1, lineEnd, nextPos);
                _inHeaders = true;
                return AlreadyEmitted;
            }
        }

        // Header line: Content-Type: application/json
        var colon = line.IndexOf(':');
        if (colon > 0)
        {
            W.Emit(CodeTokenKind.Property, Pos, Pos + colon);
            W.Emit(CodeTokenKind.Punctuation, Pos + colon, Pos + colon + 1);
            var valStart = SkipBlanks(Pos + colon + 1);
            if (valStart > Pos + colon + 1) W.Emit(CodeTokenKind.Plain, Pos + colon + 1, valStart);
            if (valStart < lineEnd) W.Emit(CodeTokenKind.String, valStart, lineEnd);
            if (nextPos > lineEnd) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
            Pos = nextPos;
            _inHeaders = true;
            return AlreadyEmitted;
        }

        W.Emit(CodeTokenKind.Plain, Pos, nextPos);
        Pos = nextPos;
        return AlreadyEmitted;
    }

    private void EmitStatusLine(ReadOnlySpan<char> line, int lineEnd, int nextPos)
    {
        var sp1 = line.IndexOf(' ');
        if (sp1 < 0)
        {
            W.Emit(CodeTokenKind.Type, Pos, lineEnd);
        }
        else
        {
            W.Emit(CodeTokenKind.Type, Pos, Pos + sp1);
            var codeStart = sp1 + 1;
            while (codeStart < line.Length && line[codeStart] == ' ') codeStart++;
            var codeEnd = codeStart;
            while (codeEnd < line.Length && char.IsAsciiDigit(line[codeEnd])) codeEnd++;
            if (codeEnd > codeStart)
            {
                W.Emit(CodeTokenKind.Number, Pos + codeStart, Pos + codeEnd);
                if (Pos + codeEnd < lineEnd) W.Emit(CodeTokenKind.Keyword, Pos + codeEnd, lineEnd);
            }
            else if (Pos + codeStart < lineEnd)
            {
                W.Emit(CodeTokenKind.Plain, Pos + codeStart, lineEnd);
            }
        }
        if (nextPos > lineEnd) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
        Pos = nextPos;
    }

    private void EmitRequestLine(ReadOnlySpan<char> line, int sp1, int lineEnd, int nextPos)
    {
        W.Emit(CodeTokenKind.Keyword, Pos, Pos + sp1);
        var targetStart = sp1 + 1;
        while (targetStart < line.Length && line[targetStart] == ' ') targetStart++;
        var httpIdx = line.LastIndexOf(" HTTP/", StringComparison.OrdinalIgnoreCase);
        if (httpIdx > targetStart)
        {
            W.Emit(CodeTokenKind.String, Pos + targetStart, Pos + httpIdx);
            W.Emit(CodeTokenKind.Type, Pos + httpIdx + 1, lineEnd);
        }
        else if (Pos + targetStart < lineEnd)
        {
            W.Emit(CodeTokenKind.String, Pos + targetStart, lineEnd);
        }
        if (nextPos > lineEnd) W.Emit(CodeTokenKind.Plain, lineEnd, nextPos);
        Pos = nextPos;
    }

    private int FindBodyEnd(int from)
    {
        var i = from;
        while (i < End)
        {
            if (StartsWith("###", i)) return i;
            var le = LineEnd(i);
            i = le < End ? le + 1 : End;
        }
        return End;
    }
}
