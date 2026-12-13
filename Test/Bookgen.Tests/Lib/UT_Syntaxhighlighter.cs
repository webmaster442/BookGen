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
    public void Highlight(string language)
    {
        var input = ReadFile($"{language}.txt").ReplaceLineEndings("\r\n");
        var expected = ReadFile($"{language}.html").ReplaceLineEndings("\n")
            .ReplaceFirst("<link rel=\"stylesheet\" href=\"default.css\">\n", "");

        var highlighter = new SyntaxHighlighter(new HtmlClassesRenderer());
        var actual = highlighter.Highlight(input, language);
        Assert.That(actual.ReplaceLineEndings("\n"), Is.EqualTo(expected));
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
