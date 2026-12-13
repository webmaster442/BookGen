//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.IO.Compression;

namespace BookGen.Vfs.DiskCache;

public sealed class DiskCache : IDiskCache
{
    private readonly IWritableFileSystem _fileSystem;

    public DiskCache(IWritableFileSystem fileSystem)
    {
        _fileSystem = fileSystem;
    }

    private static (string zipName, string entryName) KeyToFilePath(CacheKey key)
    {
        var name = $"{key.Value:x16}";
        return ($"{name[0]}.zip", name);
    }

    public bool ClearCache()
    {
        string cacheRoot = string.IsNullOrEmpty(_fileSystem.Scope) ? "." : _fileSystem.Scope;

        if (!_fileSystem.DirectoryExists(cacheRoot))
            return true;

        IEnumerable<string> zipFiles = _fileSystem.GetFiles(cacheRoot, "*.zip", false);

        foreach (string zipFile in zipFiles)
        {
            _fileSystem.Delete(zipFile);
        }
        return true;
    }

    public async Task<T?> RetrieveAsync<T>(CacheKey key, ICacheSerializer<T> serializer, CancellationToken cancellationToken)
    {
        (string zipName, string entryName) = KeyToFilePath(key);
        if (!_fileSystem.FileExists(zipName))
        {
            return default;
        }

        using (Stream readStream = _fileSystem.OpenReadStream(zipName))
        {
            using (ZipArchive archive = new ZipArchive(readStream, ZipArchiveMode.Read, leaveOpen: true))
            {
                ZipArchiveEntry? entry = archive.GetEntry(entryName);

                if (entry == null)
                {
                    return default;
                }

                using (Stream entryStream = entry.Open())
                {
                    return await serializer.DeserializeAsync(entryStream, cancellationToken);
                }
            }
        }
    }

    public async Task StoreAsync<T>(CacheKey key, T value, ICacheSerializer<T> serializer, CancellationToken cancellationToken)
    {
        (string zipName, string entryName) = KeyToFilePath(key);

        using (Stream writeStream = _fileSystem.OpenStream(zipName, FileMode.OpenOrCreate))
        {
            using (ZipArchive archive = new ZipArchive(writeStream, ZipArchiveMode.Update, leaveOpen: true))
            {
                ZipArchiveEntry? entry = archive.GetEntry(entryName);
                entry?.Delete();
                entry = archive.CreateEntry(entryName);
                using (Stream entryStream = entry.Open())
                {
                    await serializer.SerializeAsync(value, entryStream, cancellationToken);
                }
            }
        }
    }
}
