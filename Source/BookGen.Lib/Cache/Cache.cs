//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Diagnostics.CodeAnalysis;
using System.IO.Compression;
using System.Text;

namespace BookGen.Lib.Cache;

public sealed class Cache : ICache
{
    private readonly ZipArchive _zipArchive;
    private bool _disposed;

    public Cache(string fileName) 
        : this(new FileStream(fileName, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 16 * 1024))
    {
    }

    public Cache(Stream stream)
    {
        _zipArchive = new ZipArchive(stream, ZipArchiveMode.Update, false, Encoding.UTF8);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _zipArchive.Dispose();
            _disposed = true;
        }
    }

    private static string GetFileName(CacheKey key)
    {
        return Path.ChangeExtension(key.ToString(), ".cache");
    }

    public bool TryGet<T>(CacheKey key, ICacheSerializer<T> serializer, [NotNullWhen(true)] out T? value)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var fileName = GetFileName(key);
        ZipArchiveEntry? entry = _zipArchive.GetEntry(fileName);
        if (entry is null)
        {
            value = default;
            return false;
        }

        using Stream entryStream = entry.Open();
        using BinaryReader reader = new BinaryReader(entryStream, Encoding.UTF8, leaveOpen: true);

        return serializer.TryDeserialize(reader, out value);
    }

    public void StoreOrUpdate<T>(CacheKey key, T data, ICacheSerializer<T> serializer)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var fileName = GetFileName(key);
        ZipArchiveEntry? entry = _zipArchive.GetEntry(fileName);
        entry?.Delete();
        entry = _zipArchive.CreateEntry(fileName, CompressionLevel.Fastest);

        using Stream entryStream = entry.Open();
        using BinaryWriter writer = new BinaryWriter(entryStream, Encoding.UTF8, leaveOpen: true);

        serializer.Serialize(data, writer);
    }
}
