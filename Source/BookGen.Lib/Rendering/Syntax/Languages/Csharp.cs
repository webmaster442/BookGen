//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib.Rendering.Syntax.Languages;

internal class Csharp : C
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "break", "case", "catch",
        "checked", "class", "const", "continue", "default", "delegate",
        "do", "else", "enum", "event", "explicit", "extern", "false", "field",
        "finally", "fixed", "for", "foreach", "goto", "if", "implicit",
        "in", "interface", "internal", "is", "lock", "namespace",
        "new", "null", "operator", "out", "override", "params", "private",
        "protected", "public", "readonly", "ref", "return", "sealed",
        "sizeof", "stackalloc", "static", "struct", "switch",
        "this", "throw", "true", "try", "typeof", "unchecked",
        "unsafe", "using", "virtual", "volatile", "while",
        "async", "await", "nameof", "when", "partial", "yield",
        "get", "set", "add", "remove", "value", "global", "record", "init", "with",
        "required", "scoped", "file", "var", "dynamic",
        "and", "or", "not",
        "from", "where", "select", "group", "into", "orderby", "join", "let",
        "on", "equals", "by", "ascending", "descending", "union", "closed",
    };

    private static readonly HashSet<string> BuiltInTypes = new(StringComparer.Ordinal)
    {
        "int", "string", "bool", "void", "object", "byte", "sbyte", "short",
        "ushort", "uint", "long", "ulong", "float", "double", "decimal", "char",
        "nint", "nuint"
    };

    public Csharp()
    {
        LanguageId = "csharp";
    }

    public override IEnumerable<Token> Tokenize(ReadOnlySpan<char> source)
    {
        var tokens = new List<Token>();
        var pos = 0;

        while (pos < source.Length)
        {
            var ch = source[pos];

            // Skip whitespace
            if (char.IsWhiteSpace(ch))
            {
                var start = pos;
                while (pos < source.Length && char.IsWhiteSpace(source[pos]))
                    pos++;
                tokens.Add(new Token(TokenType.Text, source[start..pos].ToString()));
                continue;
            }

            // Single-line comment
            if (ch == '/' && pos + 1 < source.Length && source[pos + 1] == '/')
            {
                var start = pos;
                pos += 2;
                while (pos < source.Length && source[pos] != '\n')
                    pos++;
                tokens.Add(new Token(TokenType.Comment, source[start..pos].ToString()));
                continue;
            }

            // Multi-line comment
            if (ch == '/' && pos + 1 < source.Length && source[pos + 1] == '*')
            {
                var start = pos;
                pos += 2;
                while (pos < source.Length - 1)
                {
                    if (source[pos] == '*' && source[pos + 1] == '/')
                    {
                        pos += 2;
                        break;
                    }
                    pos++;
                }
                tokens.Add(new Token(TokenType.Comment, source.Slice(start, pos - start).ToString()));
                continue;
            }

            // Verbatim strings use doubled quotes rather than backslash escapes.
            if (ch == '@' && pos + 1 < source.Length && source[pos + 1] == '"')
            {
                var start = pos;
                pos += 2;
                while (pos < source.Length)
                {
                    if (source[pos] == '"')
                    {
                        pos++;
                        if (pos < source.Length && source[pos] == '"')
                        {
                            pos++;
                            continue;
                        }
                        break;
                    }
                    pos++;
                }
                tokens.Add(new Token(TokenType.String, source[start..pos].ToString()));
                continue;
            }

            // String literals
            if (ch == '"')
            {
                var start = pos;
                pos++;
                while (pos < source.Length)
                {
                    if (source[pos] == '\\' && pos + 1 < source.Length)
                    {
                        pos += 2; // Skip escaped character
                        continue;
                    }
                    if (source[pos] == '"')
                    {
                        pos++;
                        break;
                    }
                    pos++;
                }
                tokens.Add(new Token(TokenType.String, source[start..pos].ToString()));
                continue;
            }

            // Char literals
            if (ch == '\'')
            {
                var start = pos;
                pos++;
                while (pos < source.Length)
                {
                    if (source[pos] == '\\' && pos + 1 < source.Length)
                    {
                        pos += 2;
                        continue;
                    }
                    if (source[pos] == '\'')
                    {
                        pos++;
                        break;
                    }
                    pos++;
                }
                tokens.Add(new Token(TokenType.String, source[start..pos].ToString()));
                continue;
            }

            // Preprocessor directives
            if (ch == '#')
            {
                var start = pos;
                while (pos < source.Length && source[pos] != '\n')
                    pos++;
                tokens.Add(new Token(TokenType.Preprocessor, source[start..pos].ToString()));
                continue;
            }

            // Numbers
            if (char.IsDigit(ch))
            {
                var start = pos;
                while (pos < source.Length && (char.IsDigit(source[pos]) || source[pos] == '.' ||
                       source[pos] == 'f' || source[pos] == 'd' || source[pos] == 'm' ||
                       source[pos] == 'l' || source[pos] == 'u' || source[pos] == 'L' ||
                       source[pos] == 'U' || source[pos] == 'x' || source[pos] == 'X'))
                    pos++;
                tokens.Add(new Token(TokenType.Number, source[start..pos].ToString()));
                continue;
            }

            // Identifiers and keywords
            if (char.IsLetter(ch) || ch == '_' || ch == '@')
            {
                var start = pos;
                if (ch == '@') pos++; // Skip @ for verbatim identifiers
                while (pos < source.Length && (char.IsLetterOrDigit(source[pos]) || source[pos] == '_'))
                    pos++;

                var text = source.Slice(start, pos - start).ToString();
                var word = text.TrimStart('@');

                TokenType type = TokenType.Identifier;
                if (BuiltInTypes.Contains(word))
                    type = TokenType.Type;
                else if (Keywords.Contains(word))
                    type = TokenType.Keyword;

                tokens.Add(new Token(type, text));
                continue;
            }

            // Operators (multi-char)
            if (IsOperatorStart(ch))
            {
                var start = pos;
                pos++;
                // Check for multi-char operators
                while (pos < source.Length && IsOperatorPart(source[pos]) && !IsCommentStart(source, pos))
                {
                    pos++;
                }

                tokens.Add(new Token(TokenType.Operator, source.Slice(start, pos - start).ToString()));
                continue;
            }

            // Punctuation
            if (IsPunctuation(ch))
            {
                tokens.Add(new Token(TokenType.Punctuation, ch.ToString()));
                pos++;
                continue;
            }

            // Unknown character - treat as text
            tokens.Add(new Token(TokenType.Text, ch.ToString()));
            pos++;
        }

        return tokens;
    }
}
