//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib.Rendering.Syntax;

public interface ILanguageDefinition
{
    string LanguageId { get; }
    IEnumerable<Token> Tokenize(ReadOnlySpan<char> source);
}
