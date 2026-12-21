//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Reflection;
using System.Text;

using AngleSharp.Text;

using BookGen.Lib.Rendering.Syntax;

namespace Bookgen.Tests.Lib;

[TestFixture]
public class UT_Syntaxhighlighter
{
    [TestCase("c")]
    [TestCase("cpp")]
    [TestCase("csharp")]
    [TestCase("powershell")]
    [TestCase("protobuf")]
    public void EnsureThat_Highlight_ReturnsExpected_ForSource_File(string language)
    {
        var input = ReadFile($"{language}.txt").ReplaceLineEndings("\r\n");
        var expected = ReadFile($"{language}.html").ReplaceLineEndings("\n")
            .ReplaceFirst("<link rel=\"stylesheet\" href=\"default.css\">\n", "");

        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight(input, language);
        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [Test]
    public void EnsureThat_Highlight_Correctly_Highlights_ContinuedPreprocessor_c_cpp(
        [Values("c", "cpp")] string language,
        [Values("\n", "\r\n")] string lineEnding)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var source = $"#define VALUE \\{lineEnding}    (1 + \\{lineEnding}    2){lineEnding}int n;";
        var actual = highlighter.Highlight(source, language);
        var directiveEnd = lineEnding == "\r\n" ? "\r" : "";
        var expected = $"<pre>{Environment.NewLine}<code>{Environment.NewLine}" +
            $"<span class=\"preprocessor\">#define VALUE \\{lineEnding}    (1 + \\{lineEnding}    2){directiveEnd}</span>\n" +
            $"<span class=\"type\">int</span> <span class=\"identifier\">n</span><span class=\"punctuation\">;</span></code>{Environment.NewLine}</pre>{Environment.NewLine}";

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void EnsureThat_Highlight_Correctly_Highlights_DigitSeparators_c_cpp(
        [Values("c", "cpp")] string language,
        [Values("1'000", "1'000'000", "0'123'456", "0b1010'0110", "0B1'0",
            "0xAB'cd", "0X1'F", "1'234UL", "1'2.3'4e-5'6f", "0'12.3'4",
            ".1'2", "0x1'a.f'fp+1'0", "42")] string number)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight($"int n={number}; int m=2; char c='x';", language);
        var encodedNumber = number.Replace("'", "&#39;");
        var expected = $"<pre>\n<code>\n<span class=\"type\">int</span> <span class=\"identifier\">n</span>" +
            $"<span class=\"operator\">=</span><span class=\"number\">{encodedNumber}</span>" +
            "<span class=\"punctuation\">;</span> <span class=\"type\">int</span> " +
            "<span class=\"identifier\">m</span><span class=\"operator\">=</span>" +
            "<span class=\"number\">2</span><span class=\"punctuation\">;</span> " +
            "<span class=\"type\">char</span> <span class=\"identifier\">c</span>" +
            "<span class=\"operator\">=</span><span class=\"string\">&#39;x&#39;</span>" +
            "<span class=\"punctuation\">;</span></code>\n</pre>\n";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [Test]
    public void EnsureThat_Highlight_Correctly_Highlights_UnsignedLongLongSuffix_c_cpp(
        [Values("c", "cpp")] string language,
        [Values("42", "052", "0x2a", "0b1010")] string number,
        [Values("ULL", "Ull", "uLL", "ull", "LLU", "LLu", "llU", "llu")] string suffix,
        [Values("", "tail")] string trailingIdentifier)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight(number + suffix + trailingIdentifier, language);
        var trailingHtml = trailingIdentifier.Length == 0 ? "" : $"<span class=\"identifier\">{trailingIdentifier}</span>";
        var expected = $"<pre>\n<code>\n<span class=\"number\">{number}{suffix}</span>" +
            $"{trailingHtml}</code>\n</pre>\n";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [Test]
    public void EnsureThat_Highlight_DoesNotExtendInvalidLongLongSuffix_c_cpp(
        [Values("c", "cpp")] string language,
        [Values("ULl", "UlL", "LlU", "lLu")] string suffix)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight("42" + suffix, language);
        var expected = $"<pre>\n<code>\n<span class=\"number\">42{suffix[..2]}</span>" +
            $"<span class=\"identifier\">{suffix[2]}</span></code>\n</pre>\n";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [TestCase("c")]
    [TestCase("cpp")]
    public void EnsureThat_Highlight_Correctly_Highlights_CharacterLiteralFollowingNumber_c_cpp(string language)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight("1'X'", language);

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(
            "<pre>\n<code>\n<span class=\"number\">1</span><span class=\"string\">&#39;X&#39;</span></code>\n</pre>\n"));
    }

    [Test]
    public void EnsureThat_Highlight_Correctly_Highlights_CommentFollowingOperator_c_cpp_csharp(
        [Values("c", "cpp", "csharp")] string language,
        [Values("=", "++", "/=")] string op,
        [Values("/* comment */", "// comment\n")] string comment)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight($"x{op}{comment}1;", language);
        var commentText = comment.TrimEnd('\n');
        var trailingNewline = comment.EndsWith('\n') ? "\n" : "";
        var expected = "<pre>\n<code>\n<span class=\"identifier\">x</span>" +
            $"<span class=\"operator\">{op}</span><span class=\"comment\">{commentText}</span>{trailingNewline}" +
            "<span class=\"number\">1</span><span class=\"punctuation\">;</span></code>\n</pre>\n";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [TestCase("c")]
    [TestCase("cpp")]
    [TestCase("csharp")]
    public void EnsureThat_Highlight_Correctly_Highlights_DivisionOperators_c_cpp_csharp(string language)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight("x/=2; x/", language);

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(
            "<pre>\n<code>\n<span class=\"identifier\">x</span><span class=\"operator\">/=</span>" +
            "<span class=\"number\">2</span><span class=\"punctuation\">;</span> " +
            "<span class=\"identifier\">x</span><span class=\"operator\">/</span></code>\n</pre>\n"));
    }

    [TestCase("@\"C:\\\"", "@&quot;C:\\&quot;")]
    [TestCase("@\"a\"\"b\"", "@&quot;a&quot;&quot;b&quot;")]
    [TestCase("@\"first\nsecond\"", "@&quot;first\nsecond&quot;")]
    [TestCase("@\"\"", "@&quot;&quot;")]
    [TestCase("\"a\\\"b\"", "&quot;a\\&quot;b&quot;")]
    public void EnsureThat_Highlight_Correctly_Highlights_CsharpVerbatimStrings(string literal, string encodedLiteral)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight($"var path = {literal}; int n = 1;", "csharp");
        var expected = "<pre>\n<code>\n<span class=\"keyword\">var</span> " +
            "<span class=\"identifier\">path</span> <span class=\"operator\">=</span> " +
            $"<span class=\"string\">{encodedLiteral}</span><span class=\"punctuation\">;</span> " +
            "<span class=\"type\">int</span> <span class=\"identifier\">n</span> " +
            "<span class=\"operator\">=</span> <span class=\"number\">1</span>" +
            "<span class=\"punctuation\">;</span></code>\n</pre>\n";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [TestCase("name", "identifier")]
    [TestCase("class", "keyword")]
    [TestCase("var", "keyword")]
    [TestCase("true", "keyword")]
    [TestCase("int", "type")]
    [TestCase("string", "type")]
    public void EnsureThat_Highlight_Correctly_Highlights_CsharpVerbatimIdentifier(string word, string unescapedClass)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight($"@{word} {word}", "csharp");

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(
            $"<pre>\n<code>\n<span class=\"identifier\">@{word}</span> " +
            $"<span class=\"{unescapedClass}\">{word}</span></code>\n</pre>\n"));
    }

    [TestCase("0x2A", "")]
    [TestCase("0XFF", "")]
    [TestCase("0x0123456789abcdefABCDEF", "")]
    [TestCase("0XaBcDeF", "G")]
    [TestCase("0x2", "G")]
    [TestCase("42", "abc")]
    [TestCase("1e6", "tail")]
    public void EnsureThat_Highlight_Correctly_Highlights_PowershellNumbers(string number, string trailingIdentifier)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight(number + trailingIdentifier + ";", "powershell");
        var trailingHtml = trailingIdentifier.Length == 0 ? "" : $"<span class=\"identifier\">{trailingIdentifier}</span>";
        var expected = $"<pre>\n<code>\n<span class=\"number\">{number}</span>{trailingHtml}" +
            "<span class=\"punctuation\">;</span></code>\n</pre>\n";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [Test]
    public void EnsureThat_Highlight_Correctly_Highlights_PowershellBlockCommentFollowingOperator(
        [Values("=", "+=", "+")] string op,
        [Values("<# comment #>", "<# comment\nmore code-like text\n#>")] string comment)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight($"$x {op}{comment}1", "powershell");
        var encodedComment = comment.Replace("<", "&lt;").Replace(">", "&gt;");
        var expected = "<pre>\n<code>\n<span class=\"type\">$x</span> " +
            $"<span class=\"operator\">{op}</span><span class=\"comment\">{encodedComment}</span>" +
            "<span class=\"number\">1</span></code>\n</pre>\n";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [TestCase("$x =<1", "=&lt;")]
    [TestCase("$x =<", "=&lt;")]
    public void EnsureThat_Highlight_Correctly_Highlights_PowershellOperatorContainingLessThan(string source, string encodedOperator)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight(source, "powershell");
        var suffix = source.EndsWith('1') ? "<span class=\"number\">1</span>" : "";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(
            "<pre>\n<code>\n<span class=\"type\">$x</span> " +
            $"<span class=\"operator\">{encodedOperator}</span>{suffix}</code>\n</pre>\n"));
    }

    [Test]
    public void EnsureThat_Highlight_Correctly_Highlights_PowershellHereStringTerminatorAtLineStart(
        [Values('\'', '"')] char quote,
        [Values("\n", "\r\n", "\r")] string lineEnding)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var literal = $"@{quote}{lineEnding}text {quote}@{lineEnding} {quote}@{lineEnding}still text{lineEnding}{quote}@";
        var actual = highlighter.Highlight($"{literal}; $n=1", "powershell");
        var encodedLiteral = System.Web.HttpUtility.HtmlEncode(literal).ReplaceLineEndings("\n");
        var expected = $"<pre>\n<code>\n<span class=\"string\">{encodedLiteral}</span>" +
            "<span class=\"punctuation\">;</span> <span class=\"type\">$n</span>" +
            "<span class=\"operator\">=</span><span class=\"number\">1</span></code>\n</pre>\n";

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
    }

    [TestCase("@'\ntext '@")]
    [TestCase("@\"\ntext \"@")]
    [TestCase("@'\ntext")]
    public void EnsureThat_Highlight_Correctly_Highlights_UnterminatedPowershellHereString(string source)
    {
        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight(source, "powershell");
        var encoded = System.Web.HttpUtility.HtmlEncode(source);

        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(
            $"<pre>\n<code>\n<span class=\"string\">{encoded}</span></code>\n</pre>\n"));
    }

    private static string ReadFile(string file)
    {
        string fullName = $"Bookgen.Tests.Embeded.{file}";
        Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(fullName) 
            ?? throw new InvalidOperationException($"Resource '{fullName}' not found.");

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
