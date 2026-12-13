//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using BookGen.Lib.Internals;

using Microsoft.Extensions.Caching.Memory;

namespace BookGen.Lib.Rendering.Images;

public sealed class CachedImageService : IImgService
{
    private readonly IImgService _service;
    private readonly IMemoryCache _memoryCache;

    public CachedImageService(IImgService service, IMemoryCache memoryCache)
    {
        _service = service;
        _memoryCache = memoryCache;
    }

    public ImageResult GetImageEmbedData(string path)
    {
        ulong cacheKey = path.GetCacheKey();
        return _memoryCache.GetOrCreate(cacheKey, entry =>
        {

            entry.SetAbsoluteExpiration(TimeSpan.FromSeconds(180));
            return _service.GetImageEmbedData(path);
        })!;
    }
}
