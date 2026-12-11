namespace BookGen.Lib.Rendering.Syntax;

public interface ILanguageDefinition
{
    IReadOnlySet<string> LanguageIds { get; }
    IEnumerable<Token> Tokenize(ReadOnlySpan<char> source);
}
