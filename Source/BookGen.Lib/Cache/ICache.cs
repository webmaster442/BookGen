//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;

namespace BookGen.Lib.Cache;

public interface ICache : IDisposable
{
    bool TryGet<T>(CacheKey key, ICacheSerializer<T> serializer, [NotNullWhen(true)] out T? value);
    void StoreOrUpdate<T>(CacheKey key, T data, ICacheSerializer<T> serializer);
}
