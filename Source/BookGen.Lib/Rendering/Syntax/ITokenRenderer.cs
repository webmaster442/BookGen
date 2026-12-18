//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Text;

namespace BookGen.Lib.Rendering.Syntax;

public interface ITokenRenderer
{
    void Begin(StringBuilder buffer, string languageId);
    string End();
    void Render(Token token);
}
