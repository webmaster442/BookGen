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

    private static (string zipName, string entryName) KeyToFilePath(string key)
    {
        ulong hash = 0xcbf29ce484222325;
        foreach (char c in key)
        {
            hash ^= c;
            hash *= 0x00000100000001b3;
        }
        var name = $"{hash:x16}";
        return ($"{name[0]}.zip", name);
    }

    public bool ClearCache()
    {
        IEnumerable<string> zipFiles = _fileSystem.GetFiles(_fileSystem.Scope, "*.zip", false);
        foreach (string zipFile in zipFiles)
        {
            _fileSystem.Delete(zipFile);
        }
        return true;
    }

    public async Task<T?> RetrieveAsync<T>(string key, ICacheSerializer<T> serializer, CancellationToken cancellationToken)
    {
        try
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
                        return await serializer.DeserializeAsync(entryStream);
                    }
                }
            }
        }
        catch
        {
            return default;
        }
    }

    public async Task<bool> StoreAsync<T>(string key, T value, ICacheSerializer<T> serializer, CancellationToken cancellationToken)
    {
        try
        {
            (string zipName, string entryName) = KeyToFilePath(key);
            if (!_fileSystem.FileExists(zipName))
            {
                return default;
            }

            using (Stream writeStream = _fileSystem.OpenStream(zipName, FileMode.OpenOrCreate))
            {
                using (ZipArchive archive = new ZipArchive(writeStream, ZipArchiveMode.Update, leaveOpen: true))
                {
                    ZipArchiveEntry? entry = archive.GetEntry(entryName);
                    entry?.Delete();
                    entry = archive.CreateEntry(entryName);
                    using (Stream entryStream = entry.Open())
                    {
                        await serializer.SerializeAsync(value, entryStream);
                    }
                }
            }
            return true;
        }
        catch
        {
            return false;
        }
    }
}
