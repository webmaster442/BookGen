using System.Text;

namespace BookGen.Lib.Rendering.Syntax;

public interface ITokenRenderer
{
    void Begin(StringBuilder buffer);
    string End();
    void Render(Token token);
}
