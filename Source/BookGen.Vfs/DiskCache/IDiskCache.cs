//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Vfs.DiskCache;

public interface IDiskCache
{
    bool ClearCache();
    Task<bool> StoreAsync<T>(CacheKey key, T value, ICacheSerializer<T> serializer, CancellationToken cancellationToken);
    Task<T?> RetrieveAsync<T>(CacheKey key, ICacheSerializer<T> serializer, CancellationToken cancellationToken);
}
