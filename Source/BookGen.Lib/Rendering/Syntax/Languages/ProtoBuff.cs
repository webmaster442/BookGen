//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib.Rendering.Syntax.Languages;

internal sealed class ProtoBuff : C
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "syntax", "edition", "import", "weak", "public", "package", "option",
        "message", "enum", "service", "rpc", "returns", "stream", "extend",
        "extensions", "to", "max", "reserved", "oneof", "map", "group",
        "optional", "required", "repeated", "default", "true", "false", "inf", "nan"
    };

    private static readonly HashSet<string> Types = new(StringComparer.Ordinal)
    {
        "double", "float", "int32", "int64", "uint32", "uint64", "sint32", "sint64",
        "fixed32", "fixed64", "sfixed32", "sfixed64", "bool", "string", "bytes"
    };

    public ProtoBuff()
    {
        LanguageId = "protobuf";
    }

    public override IEnumerable<Token> Tokenize(ReadOnlySpan<char> source)
    {
        var tokens = new List<Token>();
        var pos = 0;

        while (pos < source.Length)
        {
            var start = pos;
            var ch = source[pos];
            TokenType type;

            if (char.IsWhiteSpace(ch))
            {
                while (pos < source.Length && char.IsWhiteSpace(source[pos]))
                    pos++;
                type = TokenType.Text;
            }
            else if (ch == '/' && pos + 1 < source.Length && source[pos + 1] == '/')
            {
                pos += 2;
                while (pos < source.Length && source[pos] != '\r' && source[pos] != '\n')
                    pos++;
                type = TokenType.Comment;
            }
            else if (ch == '/' && pos + 1 < source.Length && source[pos + 1] == '*')
            {
                pos += 2;
                while (pos < source.Length && !(source[pos] == '*' && pos + 1 < source.Length && source[pos + 1] == '/'))
                    pos++;
                if (pos < source.Length)
                    pos += 2;
                type = TokenType.Comment;
            }
            else if (ch == '"' || ch == '\'')
            {
                pos++;
                while (pos < source.Length && source[pos] != '\r' && source[pos] != '\n')
                {
                    if (source[pos] == '\\' && pos + 1 < source.Length && source[pos + 1] != '\r' && source[pos + 1] != '\n')
                    {
                        pos += 2;
                        continue;
                    }
                    if (source[pos++] == ch)
                        break;
                }
                type = TokenType.String;
            }
            else if (char.IsAsciiDigit(ch) || (ch == '.' && pos + 1 < source.Length && char.IsAsciiDigit(source[pos + 1])))
            {
                pos = ReadNumber(source, pos);
                type = TokenType.Number;
            }
            else if (IsIdentifierStart(ch))
            {
                pos++;
                while (pos < source.Length && IsIdentifierPart(source[pos]))
                    pos++;
                var word = source[start..pos].ToString();
                type = Keywords.Contains(word) ? TokenType.Keyword :
                    Types.Contains(word) ? TokenType.Type : TokenType.Identifier;
            }
            else
            {
                pos++;
                type = ch switch
                {
                    '=' or '+' or '-' or '<' or '>' => TokenType.Operator,
                    '{' or '}' or '[' or ']' or '(' or ')' or ';' or ',' or '.' or ':' => TokenType.Punctuation,
                    _ => TokenType.Text
                };
            }

            tokens.Add(new Token(type, source[start..pos].ToString()));
        }

        return tokens;
    }

    private static int ReadNumber(ReadOnlySpan<char> source, int pos)
    {
        if (source[pos] == '0' && pos + 2 < source.Length &&
            (source[pos + 1] == 'x' || source[pos + 1] == 'X') && IsHexDigit(source[pos + 2]))
        {
            pos += 2;
            while (pos < source.Length && IsHexDigit(source[pos]))
                pos++;
            return pos;
        }

        while (pos < source.Length && char.IsAsciiDigit(source[pos]))
            pos++;
        if (pos < source.Length && source[pos] == '.')
        {
            pos++;
            while (pos < source.Length && char.IsAsciiDigit(source[pos]))
                pos++;
        }
        if (pos < source.Length && (source[pos] == 'e' || source[pos] == 'E'))
        {
            var exponent = pos + 1;
            if (exponent < source.Length && (source[exponent] == '+' || source[exponent] == '-'))
                exponent++;
            if (exponent < source.Length && char.IsAsciiDigit(source[exponent]))
            {
                pos = exponent + 1;
                while (pos < source.Length && char.IsAsciiDigit(source[pos]))
                    pos++;
            }
        }
        return pos;
    }
}
