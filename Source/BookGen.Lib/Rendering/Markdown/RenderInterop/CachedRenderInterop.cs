//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using BookGen.Lib.Cache;
using BookGen.Lib.Domain.IO.Configuration;
using BookGen.Lib.Rendering.Images;
using BookGen.Vfs;

namespace BookGen.Lib.Rendering.Markdown.RenderInterop;

public sealed class CachedRenderInterop : IRenderInterop
{
    private readonly RenderInterop _renderInterop;
    private readonly CacheKey _imageConfigKey;
    private readonly ICache _cache;

    private bool _disposed;

    private enum ImageType
    {
        Latex,
        Mermaid,
        Nomnoml,
        PlantUml,
        QrCode
    }

    public CachedRenderInterop(IAssetSource assetSource, IProgramPathResolver programPathResolver, ICache cache, ImageConfig imageConfig)
    {
        _renderInterop = new RenderInterop(assetSource, programPathResolver, imageConfig);
        _imageConfigKey = new CacheKeyBuilder()
            .Append(imageConfig.SvgRecode)
            .Append(imageConfig.ResizeAndRecodeImages)
            .Append(imageConfig.ResizeHeight)
            .Append(imageConfig.ResizeWith)
            .Append(imageConfig.ImageQualityOnResize)
            .Build();
        _cache = cache;
    }


    public bool PreRenderCode 
    {
        get => _renderInterop.PreRenderCode;
        set => _renderInterop.PreRenderCode = value;
    }

    public void Dispose()
    {
        _renderInterop.Dispose();
        _disposed = true;
    }

    public string PrismSyntaxHighlight(string code, string language)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        CacheKey key = new CacheKeyBuilder()
            .Append(PreRenderCode)
            .Append(code)
            .Append(language)
            .Build();

        if (_cache.TryGet(key, CacheSerializers.String, out string? cachedValue))
        {
            return cachedValue;
        }

        string result = _renderInterop.PrismSyntaxHighlight(code, language);

        _cache.StoreOrUpdate(key, result, CacheSerializers.String);

        return result;
    }

    public ImageResult RenderLatex(string latex, double scale = 1)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        CacheKey key = new CacheKeyBuilder()
            .Append(_imageConfigKey)
            .Append(ImageType.Latex)
            .Append(latex)
            .Append(scale)
            .Build();

        if (_cache.TryGet(key, CacheSerializers.ImageResult, out ImageResult? cachedValue))
        {
            return cachedValue;
        }

        ImageResult result = _renderInterop.RenderLatex(latex, scale);

        if (result.CanbeCached)
        {
            _cache.StoreOrUpdate(key, result, CacheSerializers.ImageResult);
        }

        return result;
    }

    public ImageResult RenderMermaid(string mermaid)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        CacheKey key = new CacheKeyBuilder()
            .Append(_imageConfigKey)
            .Append(ImageType.Mermaid)
            .Append(mermaid)
            .Build();

        if (_cache.TryGet(key, CacheSerializers.ImageResult, out ImageResult? cachedValue))
        {
            return cachedValue;
        }

        ImageResult result = _renderInterop.RenderMermaid(mermaid);

        if (result.CanbeCached)
        {
            _cache.StoreOrUpdate(key, result, CacheSerializers.ImageResult);
        }

        return result;
    }

    public ImageResult RenderNomnoml(string nomnomlCode)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        CacheKey key = new CacheKeyBuilder()
            .Append(_imageConfigKey)
            .Append(ImageType.Nomnoml)
            .Append(nomnomlCode)
            .Build();

        if (_cache.TryGet(key, CacheSerializers.ImageResult, out ImageResult? cachedValue))
        {
            return cachedValue;
        }

        ImageResult result = _renderInterop.RenderNomnoml(nomnomlCode);

        if (result.CanbeCached)
        {
            _cache.StoreOrUpdate(key, result, CacheSerializers.ImageResult);
        }
        

        return result;
    }

    public ImageResult RenderPlantUml(string plantUml)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        CacheKey key = new CacheKeyBuilder()
            .Append(_imageConfigKey)
            .Append(ImageType.PlantUml)
            .Append(plantUml)
            .Build();

        if (_cache.TryGet(key, CacheSerializers.ImageResult, out ImageResult? cachedValue))
        {
            return cachedValue;
        }

        ImageResult result = _renderInterop.RenderPlantUml(plantUml);

        if (result.CanbeCached)
        {
            _cache.StoreOrUpdate(key, result, CacheSerializers.ImageResult);
        }

        return result;
    }

    public ImageResult RenderQrCode(string url)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        CacheKey key = new CacheKeyBuilder()
            .Append(_imageConfigKey)
            .Append(ImageType.QrCode)
            .Append(url)
            .Build();

        if (_cache.TryGet(key, CacheSerializers.ImageResult, out ImageResult? cachedValue))
        {
            return cachedValue;
        }

        ImageResult result = _renderInterop.RenderQrCode(url);
        if (result.CanbeCached)
        {
            _cache.StoreOrUpdate(key, result, CacheSerializers.ImageResult);
        }

        return result;
    }
}
