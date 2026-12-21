//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics;

using BookGen.Lib.Domain;
using BookGen.Lib.Rendering.Images;
using BookGen.Lib.Rendering.Markdown;
using BookGen.Lib.Rendering.Markdown.RenderInterop;
using BookGen.Lib.Rendering.Templates;

using BookGen.Vfs;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace BookGen.Lib.Pipeline.StaticWebsite;

internal sealed class RenderStaticPages : PipeLineStep<StaticWebState>
{
    private readonly IMemoryCache _memoryCache;

    public RenderStaticPages(StaticWebState state, IMemoryCache memoryCache) : base(state)
    {
        _memoryCache = memoryCache;
    }

    public override async Task<StepResult> ExecuteAsync(IBookEnvironment environment, ILogger logger)
    {
        var imgService = new ImgService(environment.Source, logger, environment.Configuration.StaticWebsiteConfig.Images);
        var cached = new CachedImageService(imgService, _memoryCache);
        var renderer = new TemplateEngine(logger, environment);

        using var renderInterop = new RenderInterop(environment, environment.RenderInteropSettings, logger, environment.Configuration.StaticWebsiteConfig.Images);

        var settings = new MarkdownRenderSettings(cached)
        {
            CssClasses = environment.Configuration.StaticWebsiteConfig.CssClasses,
            DeleteFirstH1 = false,
            HostUrl = environment.Configuration.StaticWebsiteConfig.DeployHost,
            RenderInterop = renderInterop,
            AutoEmbedSupportedLinks = true,
        };
        settings.RenderInterop.PreRenderCode = false;

        ParallelOptions options = new ParallelOptions
        {
        };

#if DEBUG
        if (Debugger.IsAttached)
        {
            options.MaxDegreeOfParallelism = 1;
        }
#endif

        await Parallel.ForEachAsync(environment.TableOfContents.GetFiles(), options, async (file, token) =>
        {
            using var markdown = new MarkdownConverter(settings);

            if (token.IsCancellationRequested) return;

            SourceFile sourceData = State.SourceFiles[file];

            string tempate = await environment.GetTemplate(frontMatterTemplate: sourceData.FrontMatter.Template,
                                                           fallbackTemplate: BundledAssets.TemplateStaticWeb,
                                                           defaultTemplateSelector: cfg => cfg.StaticWebsiteConfig.DefaultTempate);


            logger.LogDebug("Rendering {File}...", file);
            var viewData = new StaticViewData
            {
                Host = environment.Configuration.StaticWebsiteConfig.DeployHost,
                Content = markdown.RenderMarkdownToHtml(sourceData.Content),
                Title = sourceData.FrontMatter.Title,
                AdditionalData = sourceData.FrontMatter.Data ?? new(),
                LastModified = sourceData.LastModified,
                Toc = State.Toc,
            };

            string finalContent = renderer.Render(tempate, viewData);

            var outputName = environment.Source.GetFileNameInTargetFolder(environment.Output, file, ".html");

            await environment.Output.WriteAllTextAsync(outputName, finalContent);
        });

        return StepResult.Success;
    }
}
