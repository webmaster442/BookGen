namespace BookGen.Lib.DirectoryCache;

public interface ICacheSerializer<T>
{
    Task SerializeAsync(T value, Stream target);
    Task<T> DeserializeAsync(Stream source);
}
