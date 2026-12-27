using System.Diagnostics;
using Xunit;

namespace Klyroo.Display.Tests;

// The tests of this collection measure the processor time of the process: they run alone, so no other test adds to it, and the
// processor time does not grow when other processes load the machine, as the wall clock does.
[CollectionDefinition(nameof(CodeHighlighterPerformanceTests), DisableParallelization = true)]
public sealed class CodeHighlighterPerformanceCollection;

[Collection(nameof(CodeHighlighterPerformanceTests))]
public sealed class CodeHighlighterPerformanceTests
{
    private static readonly string[] Units = ["(;", "\"a\" ", "/ ", "$\"{", "${", "`${", "<a ", "'", "{", "#{", "<<E ", "a: ", "- ", "/*", "\\", "@"];

    private static string Join(IEnumerable<CodeToken> tokens) => string.Concat(tokens.Select(t => t.Text));

    [Theory]
    [InlineData("csharp")]
    [InlineData("javascript")]
    [InlineData("html")]
    [InlineData("css")]
    [InlineData("scss")]
    [InlineData("sql")]
    [InlineData("python")]
    [InlineData("bash")]
    [InlineData("yaml")]
    [InlineData("json")]
    public void Pathological_repetitions_finish_quickly_and_keep_the_text(string language)
    {
        var process = Process.GetCurrentProcess();
        foreach (var unit in Units)
        {
            var code = string.Concat(Enumerable.Repeat(unit, 20_000));
            process.Refresh();
            var before = process.TotalProcessorTime;
            var tokens = CodeHighlighter.Tokenize(code, CodeHighlighter.ResolveLanguage(language));
            process.Refresh();
            var spent = process.TotalProcessorTime - before;
            Assert.Equal(code, Join(tokens));
            Assert.True(spent.TotalMilliseconds < 3000, $"{language} took {spent.TotalMilliseconds:0} ms of processor time on '{unit}'");
        }
    }

    // A statement start looks ahead for its { ; or } to tell a selector from a declaration. A ';' inside parentheses ends the
    // statement for the lexer but not for the look-ahead: each of those statements used to read the next 1000 characters again.
    [Theory]
    [InlineData("css", "(;")]
    [InlineData("scss", "(;")]
    [InlineData("less", "(;")]
    [InlineData("css", "a(b;")]
    [InlineData("scss", "a { b: c(; }")]
    public void The_css_look_ahead_reads_each_character_about_once(string language, string unit)
    {
        var code = string.Concat(Enumerable.Repeat(unit, 20_000));
        CssLexer.ScannedAhead = 0;

        var tokens = CodeHighlighter.Tokenize(code, CodeHighlighter.ResolveLanguage(language));

        Assert.Equal(code, Join(tokens));
        Assert.InRange(CssLexer.ScannedAhead, 0, 2L * code.Length);
    }
}
