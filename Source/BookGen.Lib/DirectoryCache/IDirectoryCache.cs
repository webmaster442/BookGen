//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Lib.DirectoryCache;

public interface IDirectoryCache
{
    bool ClearCache();
    Task<bool> StoreAsync<T>(string key, T value, ICacheSerializer<T> serializer);
    Task<CacheResult<T>> RetrieveAsync<T>(string key, ICacheSerializer<T> serializer);
}
