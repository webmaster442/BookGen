using System.IO.Compression;
using System.Text;

namespace BookGen.Lib.Cache;

public sealed class Cache : IDisposable
{
    private readonly ZipArchive _zipArchive;
    private bool _disposed;

    public Cache(Stream stream)
    {
        _zipArchive = new ZipArchive(stream, ZipArchiveMode.Update);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _zipArchive.Dispose();
            _disposed = true;
        }
    }

    public void Store<T>(string @namespace,
                         string key,
                         T data,
                         ICacheSerializer<T> serializer)
    {
        string finalName = string.IsNullOrWhiteSpace(@namespace)
            ? key
            : $"{@namespace}/{key}";

        ZipArchiveEntry? entry = _zipArchive.GetEntry(finalName);
        entry?.Delete();
        entry = _zipArchive.CreateEntry(finalName, CompressionLevel.Fastest);


        using Stream entryStream = entry.Open();
        using BinaryWriter writer = new BinaryWriter(entryStream, Encoding.UTF8, leaveOpen: true);

        serializer.Serialize(data, writer);
    }

    public T? Get<T>(string @namespace, string key, ICacheSerializer<T> serializer)
    {
        string finalName = string.IsNullOrWhiteSpace(@namespace)
            ? key
            : $"{@namespace}/{key}";

        ZipArchiveEntry? entry = _zipArchive.GetEntry(finalName);

        if (entry is null)
        {
            return default;
        }

        using Stream entryStream = entry.Open();
        using BinaryReader reader = new BinaryReader(entryStream, Encoding.UTF8, leaveOpen: true);

        return serializer.Deserialize(reader);
    }
}
