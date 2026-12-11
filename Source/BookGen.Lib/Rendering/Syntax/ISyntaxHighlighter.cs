using System.Text;

namespace BookGen.Lib.Rendering.Syntax;

public interface ISyntaxHighlighter
{
    string Highlight(string source, string languageId);
}

public sealed class SyntaxHighlighter : ISyntaxHighlighter
{
    private readonly List<ILanguageDefinition> _languageDefinitions;
    private readonly ITokenRenderer _tokenRenderer;
    private readonly StringBuilder _buffer;

    public SyntaxHighlighter(ITokenRenderer tokenRenderer)
    {
        _buffer = new StringBuilder(8192);
        _languageDefinitions =
        [
            new Languages.C(),
            new Languages.Powershell()
        ];
        _tokenRenderer = tokenRenderer;
    }

    public string Highlight(string source, string languageId)
    {
        if (string.IsNullOrEmpty(source))
        {
            return string.Empty;
        }

        ILanguageDefinition? languageDefinition = _languageDefinitions.FirstOrDefault(ld => ld.LanguageIds.Contains(languageId));

        _tokenRenderer.Begin(_buffer);

        if (languageDefinition is null)
        {
            // If no language definition is found, treat the entire source as plain text.
            _tokenRenderer.Render(new Token(TokenType.Text, source));
        }
        else
        {
            IEnumerable<Token> tokens = languageDefinition.Tokenize(source.AsSpan());
            foreach (var token in tokens)
            {
                _tokenRenderer.Render(token);
            }
        }

        return _tokenRenderer.End();
    }
}
