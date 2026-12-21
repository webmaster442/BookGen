//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib.Rendering.Syntax.Languages;

internal class C : ILanguageDefinition
{
    public C()
    {
        LanguageId = "c";
    }

    public string LanguageId { get; protected set; }

    protected static readonly HashSet<string> CKeywords = new(StringComparer.Ordinal)
    {
        "if", "else", "for", "while", "do", "switch", "case", "default", "break",
        "continue", "return", "goto", "typedef", "struct", "union", "enum",
        "static", "extern", "auto", "register", "const", "volatile", "restrict",
        "inline", "sizeof", "typeof", "typeof_unqual", "__typeof__", "__typeof_unqual__",
        "_Alignas", "_Alignof", "_Atomic", "_BitInt", "_Bool", "_Complex", "_Generic",
        "_Imaginary", "_Noreturn", "_Pragma", "_Static_assert", "_Thread_local",
        "alignas", "alignof", "constexpr", "nullptr", "static_assert", "thread_local",
        "asm", "__asm", "__asm__", "__attribute__", "__declspec", "__extension__",
        "__restrict", "__restrict__"
    };

    protected static readonly HashSet<string> CTypes = new(StringComparer.Ordinal)
    {
        "void", "char", "short", "int", "long", "float", "double", "signed",
        "unsigned", "size_t", "ssize_t", "ptrdiff_t", "intptr_t", "uintptr_t",
        "int8_t", "int16_t", "int32_t", "int64_t", "uint8_t", "uint16_t",
        "uint32_t", "uint64_t", "int_least8_t", "int_least16_t", "int_least32_t",
        "int_least64_t", "uint_least8_t", "uint_least16_t", "uint_least32_t",
        "uint_least64_t", "int_fast8_t", "int_fast16_t", "int_fast32_t",
        "int_fast64_t", "uint_fast8_t", "uint_fast16_t", "uint_fast32_t",
        "uint_fast64_t", "intmax_t", "uintmax_t", "wchar_t", "wint_t",
        "char8_t", "char16_t", "char32_t", "time_t", "clock_t", "va_list", "bool",
        "_Decimal32", "_Decimal64", "_Decimal128", "_Float16", "_Float32",
        "_Float64", "_Float128", "__int128", "__uint128_t", "FILE", "NULL"
    };

    private static readonly HashSet<string> Literals = new(StringComparer.Ordinal)
    {
        "true", "false", "nullptr", "NULL"
    };

    public virtual IEnumerable<Token> Tokenize(ReadOnlySpan<char> source)
    {
        var tokens = new List<Token>();
        var pos = 0;

        while (pos < source.Length)
        {
            var ch = source[pos];

            // Whitespace
            if (char.IsWhiteSpace(ch))
            {
                var start = pos;
                while (pos < source.Length && char.IsWhiteSpace(source[pos]))
                    pos++;
                tokens.Add(new Token(TokenType.Text, source.Slice(start, pos - start).ToString()));
                continue;
            }

            // Preprocessor directives
            if (ch == '#')
            {
                var start = pos;
                pos++;
                // Skip whitespace after #
                while (pos < source.Length && char.IsWhiteSpace(source[pos]))
                    pos++;
                // Read directive name
                while (pos < source.Length && (char.IsLetterOrDigit(source[pos]) || source[pos] == '_'))
                    pos++;
                // Read rest of line (including line continuations with \)
                while (pos < source.Length)
                {
                    if (source[pos] == '\\' && pos + 1 < source.Length)
                    {
                        if (source[pos + 1] == '\n')
                        {
                            pos += 2;
                            continue;
                        }
                        if (source[pos + 1] == '\r' && pos + 2 < source.Length && source[pos + 2] == '\n')
                        {
                            pos += 3;
                            continue;
                        }
                    }
                    if (source[pos] == '\n')
                        break;
                    pos++;
                }
                tokens.Add(new Token(TokenType.Preprocessor, source.Slice(start, pos - start).ToString()));
                continue;
            }

            // Single-line comments
            if (ch == '/' && pos + 1 < source.Length && source[pos + 1] == '/')
            {
                var start = pos;
                pos += 2;
                while (pos < source.Length && source[pos] != '\n')
                    pos++;
                tokens.Add(new Token(TokenType.Comment, source.Slice(start, pos - start).ToString()));
                continue;
            }

            // Multi-line comments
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

            // C/C++ string and character literals, including prefixed and raw strings
            if (TryReadPrefixedLiteral(source, pos, out var literalEnd))
            {
                var start = pos;
                pos = literalEnd;
                tokens.Add(new Token(TokenType.String, source.Slice(start, pos - start).ToString()));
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
                        pos += 2;
                        continue;
                    }
                    if (source[pos] == '"')
                    {
                        pos++;
                        break;
                    }
                    pos++;
                }
                tokens.Add(new Token(TokenType.String, source.Slice(start, pos - start).ToString()));
                continue;
            }

            // Character literals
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
                tokens.Add(new Token(TokenType.String, source.Slice(start, pos - start).ToString()));
                continue;
            }

            // Numbers
            if (char.IsDigit(ch) || (ch == '.' && pos + 1 < source.Length && char.IsDigit(source[pos + 1])))
            {
                var start = pos;
                var isHex = false;
                var isBinary = false;
                var isExponent = false;

                if (ch == '0' && pos + 1 < source.Length)
                {
                    if (source[pos + 1] == 'x' || source[pos + 1] == 'X')
                    {
                        isHex = true;
                        pos += 2;
                    }
                    else if (source[pos + 1] == 'b' || source[pos + 1] == 'B')
                    {
                        isBinary = true;
                        pos += 2;
                    }
                    }

                    while (pos < source.Length)
                    {
                        var current = source[pos];

                        if (current == '\'' && pos > start && pos + 1 < source.Length &&
                            IsNumberDigit(source[pos - 1], isHex && !isExponent, isBinary) &&
                            IsNumberDigit(source[pos + 1], isHex && !isExponent, isBinary))
                        {
                            pos++;
                            continue;
                        }

                        if (isBinary)
                    {
                        if (current == '0' || current == '1')
                        {
                            pos++;
                            continue;
                        }
                    }
                    else if (char.IsDigit(current))
                    {
                        pos++;
                        continue;
                    }

                    if (isHex && !isExponent && IsHexDigit(current))
                    {
                        pos++;
                        continue;
                    }

                    if (!isBinary && !isExponent && current == '.')
                    {
                        pos++;
                        continue;
                    }

                    if (!isBinary && !isExponent &&
                        (isHex ? current == 'p' || current == 'P' : current == 'e' || current == 'E'))
                    {
                        isExponent = true;
                        pos++;
                        if (pos < source.Length && (source[pos] == '+' || source[pos] == '-'))
                            pos++;
                        continue;
                    }

                    if (current == 'L' || current == 'U' || current == 'F' || current == 'l' || current == 'u' || current == 'f')
                    {
                        if (pos + 2 < source.Length &&
                            (((current == 'U' || current == 'u') &&
                              (source[pos + 1] == 'L' || source[pos + 1] == 'l') && source[pos + 2] == source[pos + 1]) ||
                             ((current == 'L' || current == 'l') && source[pos + 1] == current &&
                              (source[pos + 2] == 'U' || source[pos + 2] == 'u'))))
                        {
                            pos += 3;
                        }
                        else
                        {
                            pos++;
                            if (pos < source.Length && (source[pos] == 'L' || source[pos] == 'l' || source[pos] == 'U' || source[pos] == 'u'))
                                pos++;
                        }
                        break;
                    }

                    break;
                }

                tokens.Add(new Token(TokenType.Number, source.Slice(start, pos - start).ToString()));
                continue;
            }

            // Identifiers and keywords
            if (IsIdentifierStart(ch))
            {
                var start = pos;
                pos++;
                while (pos < source.Length && IsIdentifierPart(source[pos]))
                    pos++;

                var text = source[start..pos].ToString();

                TokenType type = TokenType.Identifier;
                if (CKeywords.Contains(text))
                    type = TokenType.Keyword;
                else if (CTypes.Contains(text))
                    type = TokenType.Type;
                else if (Literals.Contains(text))
                    type = TokenType.Keyword;

                tokens.Add(new Token(type, text));
                continue;
            }

            // Operators
            if (IsOperatorStart(ch))
            {
                var start = pos;
                pos++;
                // Multi-character operators
                while (pos < source.Length && IsOperatorPart(source[pos]) &&
                    !(source[pos] == '.' && pos + 1 < source.Length && char.IsDigit(source[pos + 1])) &&
                    !IsCommentStart(source, pos))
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

            // Everything else
            tokens.Add(new Token(TokenType.Text, ch.ToString()));
            pos++;
        }

        return tokens;
    }

    protected static bool IsIdentifierStart(char ch) =>
        char.IsLetter(ch) || ch == '_';

    protected static bool IsIdentifierPart(char ch) =>
        char.IsLetterOrDigit(ch) || ch == '_';

    protected static bool IsOperatorStart(char ch) =>
        ch == '+' || ch == '-' || ch == '*' || ch == '/' || ch == '%' ||
        ch == '=' || ch == '!' || ch == '<' || ch == '>' || ch == '&' ||
        ch == '|' || ch == '^' || ch == '~' || ch == '?' || ch == ':' ||
        ch == '.';

    protected static bool IsOperatorPart(char ch) =>
        ch == '+' || ch == '-' || ch == '=' || ch == '&' || ch == '|' ||
        ch == '<' || ch == '>' || ch == '?' || ch == '!' || ch == '*' ||
        ch == '/' || ch == '%' || ch == '.' || ch == ':' || ch == '^' || ch == '~';

    protected static bool IsCommentStart(ReadOnlySpan<char> source, int pos) =>
        source[pos] == '/' && pos + 1 < source.Length &&
        (source[pos + 1] == '/' || source[pos + 1] == '*');

    protected static bool IsPunctuation(char ch) =>
        ch == '{' || ch == '}' || ch == '(' || ch == ')' || ch == '[' || ch == ']' ||
        ch == ';' || ch == ',' || ch == ':';

    protected static bool TryReadPrefixedLiteral(ReadOnlySpan<char> source, int start, out int end)
    {
        end = start;
        var pos = start;

        if (pos < source.Length && source[pos] == 'u' && pos + 1 < source.Length && source[pos + 1] == '8')
            pos += 2;
        else if (pos < source.Length && (source[pos] == 'L' || source[pos] == 'u' || source[pos] == 'U'))
            pos++;

        if (pos < source.Length && pos + 1 < source.Length &&
            (source[pos] == 'R' && source[pos + 1] == '"'))
        {
            pos++;
        }

        if (pos >= source.Length || (source[pos] != '"' && source[pos] != '\''))
            return false;

        if (pos > start && pos + 1 < source.Length && source[pos - 1] == 'R' && source[pos] == '"')
        {
            pos++;
            var delimiterStart = pos;
            while (pos < source.Length && source[pos] != '(')
            {
                if (source[pos] == ' ' || source[pos] == '\t' || source[pos] == '\r' || source[pos] == '\n' ||
                    source[pos] == '\\' || source[pos] == ')' || pos - delimiterStart >= 16)
                    return false;
                pos++;
            }

            if (pos >= source.Length)
                return false;

            var delimiter = source.Slice(delimiterStart, pos - delimiterStart);
            pos++;

            while (pos < source.Length)
            {
                if (source[pos] == ')' && pos + delimiter.Length + 1 < source.Length)
                {
                    if (source.Slice(pos + 1, delimiter.Length).SequenceEqual(delimiter) &&
                        source[pos + delimiter.Length + 1] == '"')
                    {
                        end = pos + delimiter.Length + 2;
                        return true;
                    }
                }
                pos++;
            }

            end = source.Length;
            return true;
        }

        var quote = source[pos];
        pos++;
        while (pos < source.Length)
        {
            if (source[pos] == '\\' && pos + 1 < source.Length)
            {
                pos += 2;
                continue;
            }
            if (source[pos] == quote)
            {
                pos++;
                end = pos;
                return true;
            }
            pos++;
        }

        end = source.Length;
        return true;
    }

    private static bool IsNumberDigit(char ch, bool isHex, bool isBinary) =>
        isBinary ? ch == '0' || ch == '1' : isHex ? IsHexDigit(ch) : char.IsDigit(ch);

    protected static bool IsHexDigit(char ch) =>
        char.IsDigit(ch) || (ch >= 'a' && ch <= 'f') || (ch >= 'A' && ch <= 'F');
}
