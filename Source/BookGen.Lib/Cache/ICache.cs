using System.Diagnostics.CodeAnalysis;

namespace BookGen.Lib.Cache;

public interface ICache : IDisposable
{
    bool TryGet<T>(string @namespace, string key, ICacheSerializer<T> serializer, [NotNullWhen(true)] out T? value);
    void StoreOrUpdate<T>(string @namespace, string key, T data, ICacheSerializer<T> serializer);
}
