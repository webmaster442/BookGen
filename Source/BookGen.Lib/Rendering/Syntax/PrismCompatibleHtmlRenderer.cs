//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Text;

namespace BookGen.Lib.Rendering.Syntax;

internal sealed class PrismCompatibleHtmlRenderer : HtmlClassesRenderer
{
    public override void Begin(StringBuilder buffer, string languageId)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        _buffer = buffer;
        _buffer
            .Clear()
            .Append($"<pre><code class=\"language-{languageId}\">");
    }

    protected override string GetClass(TokenType type)
    {
        return type switch
        {
            TokenType.Text => string.Empty,
            TokenType.Keyword => "token keyword",
            TokenType.Type => "token class-name",
            TokenType.String => "token string",
            TokenType.Comment => "token comment",
            TokenType.Number => "token number",
            TokenType.Operator => "token operator",
            TokenType.Punctuation => "token punctuation",
            TokenType.Identifier => "token variable",
            TokenType.Preprocessor => "token italic",
            _ => string.Empty,
        };
    }
}
