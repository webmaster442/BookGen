//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Text;

namespace BookGen.Lib.Rendering.Syntax;

public sealed class SyntaxHighlighter
{
    private readonly Dictionary<string, ILanguageDefinition> _languageDefinitions;
    private readonly ITokenRenderer _tokenRenderer;
    private readonly StringBuilder _buffer;

    public SyntaxHighlighter(ITokenRenderer tokenRenderer)
    {
        _buffer = new StringBuilder(8192);
        _languageDefinitions = new Dictionary<string, ILanguageDefinition>(StringComparer.OrdinalIgnoreCase);
        RegisterLanguageDefinition(new Languages.C());
        RegisterLanguageDefinition(new Languages.CPlusPlus());
        RegisterLanguageDefinition(new Languages.Csharp());
        RegisterLanguageDefinition(new Languages.Powershell(), "pwsh");
        RegisterLanguageDefinition(new Languages.ProtoBuff(), "proto");
        _tokenRenderer = tokenRenderer;
    }

    private void RegisterLanguageDefinition(ILanguageDefinition languageDefinition, params string[] aliases)
    {
        _languageDefinitions.Add(languageDefinition.LanguageId, languageDefinition);
        foreach (var alias in aliases)
            _languageDefinitions.Add(alias, languageDefinition);
    }

    public IEnumerable<string> KnownLanguageIds
        => _languageDefinitions.Keys;

    public string Highlight(string source, string languageId)
    {
        if (string.IsNullOrEmpty(source))
        {
            return string.Empty;
        }

        _languageDefinitions.TryGetValue(languageId, out ILanguageDefinition? languageDefinition);

        _tokenRenderer.Begin(_buffer, languageId);

        if (languageDefinition is null)
        {
            // If no language definition is found, treat the entire source as plain text.
            _tokenRenderer.Render(new Token(TokenType.Text, source));
        }
        else
        {
            IEnumerable<Token> tokens = languageDefinition.Tokenize(source.AsSpan());
            foreach (Token token in tokens)
            {
                _tokenRenderer.Render(token);
            }
        }

        return _tokenRenderer.End();
    }
}
