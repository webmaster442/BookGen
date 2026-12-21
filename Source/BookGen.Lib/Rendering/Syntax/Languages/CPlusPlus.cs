//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib.Rendering.Syntax.Languages;

internal sealed class CPlusPlus : C
{
    private static readonly HashSet<string> CppKeywords = new(StringComparer.Ordinal)
    {
        "alignas", "alignof", "and", "and_eq", "asm", "auto", "bitand", "bitor",
        "catch", "class", "compl", "concept", "consteval", "constexpr", "constinit",
        "const_cast", "co_await", "co_return", "co_yield", "decltype", "delete",
        "dynamic_cast", "explicit", "export", "false", "final", "friend", "import",
        "module", "mutable", "namespace", "new", "noexcept", "not", "not_eq", "nullptr",
        "operator", "or", "or_eq", "override", "private", "protected", "public",
        "reinterpret_cast", "requires", "static_assert", "static_cast", "template",
        "this", "thread_local", "throw", "true", "try", "typeid", "typename", "using",
        "virtual", "xor", "xor_eq"
    };

    private static readonly HashSet<string> CppTypes = new(StringComparer.Ordinal)
    {
        "bool", "char8_t", "char16_t", "char32_t", "string", "wstring", "u16string",
        "u32string", "wstring_view", "string_view", "u16string_view", "u32string_view",
        "vector", "array", "deque", "list", "forward_list", "map", "multimap", "set",
        "multiset", "unordered_map", "unordered_multimap", "unordered_set",
        "unordered_multiset", "pair", "tuple", "optional", "variant", "any", "span",
        "unique_ptr", "shared_ptr", "weak_ptr", "expected", "filesystem", "chrono",
        "initializer_list", "reference_wrapper", "basic_string", "basic_string_view",
        "thread", "mutex", "atomic", "function", "promise", "future", "numeric_limits",
        "istream", "ostream", "iostream", "ifstream", "ofstream", "fstream"
    };

    public CPlusPlus()
    {
        LanguageId = "cpp";
    }

    public override IEnumerable<Token> Tokenize(ReadOnlySpan<char> source)
    {
        var tokens = base.Tokenize(source).ToList();

        for (var i = 0; i < tokens.Count; i++)
        {
            Token token = tokens[i];

            if (token.TokenType == TokenType.Identifier)
            {
                if (CppKeywords.Contains(token.Value))
                    tokens[i] = new Token(TokenType.Keyword, token.Value);
                else if (CppTypes.Contains(token.Value))
                    tokens[i] = new Token(TokenType.Type, token.Value);
            }

            if (i + 1 < tokens.Count && token.TokenType == TokenType.Operator &&
                token.Value == ":" && tokens[i + 1].TokenType == TokenType.Operator &&
                tokens[i + 1].Value == ":")
            {
                tokens[i] = new Token(TokenType.Operator, "::");
                tokens.RemoveAt(i + 1);
            }
        }

        return tokens;
    }
}
