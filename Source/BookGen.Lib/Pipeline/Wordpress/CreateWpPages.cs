//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics;
using System.Globalization;
using System.Text;

using BookGen.Lib.Domain;
using BookGen.Lib.Domain.IO;
using BookGen.Lib.Domain.Wordpress;
using BookGen.Lib.Internals;
using BookGen.Lib.Rendering;
using BookGen.Lib.Rendering.Images;
using BookGen.Lib.Rendering.Markdown;
using BookGen.Lib.Rendering.Markdown.RenderInterop;
using BookGen.Lib.Rendering.Templates;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace BookGen.Lib.Pipeline.Wordpress;

internal sealed class CreateWpPages : PipeLineStep<WpState>
{
    private readonly IMemoryCache _memoryCache;

#if DEBUG
    private readonly HashSet<int> _usedids;
#endif

    public CreateWpPages(WpState state, IMemoryCache memoryCache) : base(state)
    {
        _memoryCache = memoryCache;
#if DEBUG
        _usedids = [];
#endif
    }

    private static string EncodeTitle(string title)
    {
        string? normalizedString = title.Trim().Normalize(NormalizationForm.FormD);
        var stringBuilder = new StringBuilder();

        foreach (char c in normalizedString)
        {
            UnicodeCategory unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);
            if (unicodeCategory != UnicodeCategory.NonSpacingMark)
            {
                stringBuilder.Append(c);
            }
        }
        return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
    }

    private List<PostCategory>? CreateCategories(string[] tagArray, string tagCategory)
    {
        var result = new List<PostCategory>(tagArray.Length);
        foreach (var tag in tagArray)
        {
            result.Add(new PostCategory
            {
                Domain = tagCategory,
                Value = tag,
                Nicename = tag.ToUrlNiceName()
            });
        }
        return result;
    }

    private Item CreateItem(int uid,
                            int parent,
                            int order,
                            string content,
                            string title,
                            string path,
                            IBookEnvironment environment)
    {
#if DEBUG
        if (_usedids.Contains(uid))
        {
            //UID mismatch. Some kind of generator error
            Debugger.Break();
        }
        _usedids.Add(uid);
#endif

        return new Item
        {
            Content = content,
            Title = title,
            PubDate = DateTime.Now.ToWordpressTime(),
            Post_date = DateTime.Now.ToWordpressPostDate(),
            Post_date_gmt = DateTime.UtcNow.ToWordpressPostDate(),
            Menu_order = order,
            Ping_status = "closed",
            Comment_status = environment.Configuration.WordpressConfig.AllowComments ? "open" : "closed",
            Is_sticky = "0",
            Postmeta =
            [
                new Postmeta { Meta_key = "", Meta_value = "" }
            ],
            Post_password = "",
            Status = "publish",
            Post_name = EncodeTitle(title),
            Post_id = uid,
            Post_parent = parent,
            Post_type = environment.Configuration.WordpressConfig.ItemType,
            Link = path,
            Creator = "bookgen@github.com",
            Description = "",
            Guid = new Domain.Wordpress.Guid
            {
                IsPermaLink = false,
                Text = $"{environment.Configuration.WordpressConfig.DeployHost}?page_id={uid}",
            },
        };
    }

    public override async Task<StepResult> ExecuteAsync(IBookEnvironment environment, ILogger logger)
    {
        logger.LogInformation("Creating pages...");

        var imgService = new ImgService(environment.Source, logger, environment.Configuration.WordpressConfig.Images);
        var cached = new CachedImageService(imgService, _memoryCache);
        var renderer = new TemplateEngine(logger, environment);

        using var renderInterop = new RenderInterop(environment, environment.RenderInteropSettings, logger, environment.Configuration.WordpressConfig.Images);

        var settings = new MarkdownRenderSettings(cached)
        {
            CssClasses = environment.Configuration.WordpressConfig.CssClasses,
            DeleteFirstH1 = true,
            HostUrl = environment.Configuration.WordpressConfig.DeployHost,
            RenderInterop = renderInterop,
            AutoEmbedSupportedLinks = true,
        };
        settings.RenderInterop.PreRenderCode = false;

        using var markdown = new MarkdownConverter(settings);

        int mainorder = 0;
        int uid = 2000;
        int globalparent = 0;

        string title = environment.Configuration.BookTitle;
        string path = $"{environment.Configuration.WordpressConfig.DeployHost}{EncodeTitle(title)}";

        Item parent = CreateItem(uid: uid,
                                 parent: 0,
                                 order: mainorder,
                                 content: string.Empty,
                                 title: title,
                                 path: path,
                                 environment: environment);

        State.CurrentChannel!.Item.Add(parent);
        globalparent = uid;
        ++uid;

        foreach (TocChapter chapter in environment.TableOfContents.Chapters)
        {
            string chapterPath = $"{environment.Configuration.StaticWebsiteConfig.DeployHost}{EncodeTitle(chapter.Title)}";
            int parent_uid = uid;

            Item chapterItem = CreateItem(uid: uid,
                                          parent: globalparent,
                                          order: mainorder,
                                          content: string.Empty,
                                          title: chapter.Title,
                                          path: chapterPath,
                                          environment: environment);

            State.CurrentChannel!.Item.Add(chapterItem);
            int suborder = 0;
            uid++;

            foreach (var file in chapter.Files)
            {
                logger.LogDebug("Processing file {File}...", file);

                SourceFile sourceData = await environment.Source.GetSourceFile(file, logger);
                string subpath = $"{environment.Configuration.WordpressConfig.DeployHost}{EncodeTitle(chapter.Title)}/{EncodeTitle(sourceData.FrontMatter.Title)}";

                string template = await environment.GetTemplate(frontMatterTemplate: sourceData.FrontMatter.Template,
                                                               fallbackTemplate: BundledAssets.TemplateBlank,
                                                               defaultTemplateSelector: cfg => cfg.WordpressConfig.DefaultTempate);

                var viewData = new ViewData
                {
                    Content = markdown.RenderMarkdownToHtml(sourceData.Content),
                    Title = sourceData.FrontMatter.Title,
                    Host = environment.Configuration.WordpressConfig.DeployHost,
                    LastModified = sourceData.LastModified,
                };

                string content = renderer.Render(template, viewData);

                Item result = CreateItem(uid: uid,
                                         parent: parent_uid,
                                         order: suborder,
                                         content: content,
                                         title: sourceData.FrontMatter.Title,
                                         path: subpath,
                                         environment: environment);

                result.Category = CreateCategories(sourceData.FrontMatter.TagArray,
                                                   environment.Configuration.WordpressConfig.TagCategory);

                State.CurrentChannel.Item.Add(result);
                ++suborder;
                ++uid;
            }
            ++mainorder;
        }
        return StepResult.Success;
    }
}
