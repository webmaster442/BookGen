//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Text;
using System.Web;

namespace BookGen.Lib.Rendering.Syntax;

internal class HtmlClassesRenderer : ITokenRenderer
{
    protected StringBuilder? _buffer;

    public virtual void Begin(StringBuilder buffer, string languageId)
    {
        ArgumentNullException.ThrowIfNull(buffer);

        _buffer = buffer;
        _buffer
            .Clear()
            .AppendLine("<pre>")
            .AppendLine("<code>");
    }

    public string End()
    {
        if (_buffer is null)
        {
            throw new InvalidOperationException("Begin must be called before End.");
        }

        _buffer
            .AppendLine("</code>")
            .AppendLine("</pre>");

        return _buffer.ToString();
    }

    public void Render(Token token)
    {
        if (_buffer is null)
        {
            throw new InvalidOperationException("Begin must be called before Render.");
        }

        string classToEmit = GetClass(token.TokenType);
        string htmlTokenValue = HttpUtility.HtmlEncode(token.Value);
        if (!string.IsNullOrEmpty(classToEmit))
        {
            _buffer.Append($"<span class=\"{classToEmit}\">{htmlTokenValue}</span>");
        }
        else
        {
            _buffer.Append(htmlTokenValue);
        }
    }

    protected virtual string GetClass(TokenType type)
    {
        return type switch
        {
            TokenType.Text => string.Empty, //no token
            TokenType.Keyword => "keyword",
            TokenType.Type => "type",
            TokenType.String => "string",
            TokenType.Comment => "comment",
            TokenType.Number => "number",
            TokenType.Operator => "operator",
            TokenType.Punctuation => "punctuation",
            TokenType.Identifier => "identifier",
            TokenType.Preprocessor => "preprocessor",
            _ => string.Empty,
        };
    }
}
