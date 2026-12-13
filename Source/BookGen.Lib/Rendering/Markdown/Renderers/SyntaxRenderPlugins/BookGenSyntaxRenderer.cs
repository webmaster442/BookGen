//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using BookGen.Lib.Rendering.Syntax;

namespace BookGen.Lib.Rendering.Markdown.Renderers.SyntaxRenderPlugins;

internal sealed class BookGenSyntaxRenderer : SyntaxRendererPlugin
{
    private readonly SyntaxHighlighter _syntaxHighlighter;

    public BookGenSyntaxRenderer()
    {
        _syntaxHighlighter = new SyntaxHighlighter(new PrismCompatibleHtmlRenderer());
        LanguageMonikers = _syntaxHighlighter.KnownLanguageIds.ToArray();
    }

    public override bool IsPreRenderSwitchAware
        => true;

    public override string[] LanguageMonikers { get; }

    public override string Render(string code, string parsedLanguageMoniker)
        => _syntaxHighlighter.Highlight(code, parsedLanguageMoniker);
}
