//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib.Rendering.Syntax;

public enum TokenType
{
    Text,
    Keyword,
    Type,
    String,
    Comment,
    Number,
    Operator,
    Punctuation,
    Identifier,
    Preprocessor
}
