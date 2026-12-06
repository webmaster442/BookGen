//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

using System.Text;

namespace BookGen.Lib.DirectoryCache;

public sealed class DirectoryCache : IDirectoryCache
{
    private readonly string _directory;

    public DirectoryCache(string cacheDirectory)
    {
        if (!Directory.Exists(cacheDirectory))
            throw new DirectoryNotFoundException($"The cache directory '{cacheDirectory}' does not exist.");

        _directory = cacheDirectory;
    }

    private static string KeyToFilePath(string key)
    {
        ulong hash = 0xcbf29ce484222325;
        foreach (var c in key)
        {
            hash ^= c;
            hash *= 0x00000100000001b3;
        }
        const string alphabet = "abcdefghijklmnopqrstuvwxyz0123456789";
        StringBuilder stringBuilder = new StringBuilder();
        while (hash > 0)
        {
            int index = (int)(hash % (ulong)alphabet.Length);
            stringBuilder.Append(alphabet[index]);
            hash /= (ulong)alphabet.Length;
        }
        return stringBuilder.ToString();
    }

    public bool ClearCache()
    {
        var files = Directory.GetFiles(_directory);
        try
        {
            foreach (var file in files)
            {
                File.Delete(file);
            }
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public async Task<CacheResult<T>> RetrieveAsync<T>(string key, ICacheSerializer<T> serializer)
    {
        try
        {
            var fullPath = Path.Combine(_directory, KeyToFilePath(key));
            if (!File.Exists(fullPath))
            {
                return new CacheResult<T>.Error($"Cache file '{fullPath}' does not exist.");
            }

            using (FileStream stream = File.OpenRead(fullPath))
            {
                var value = await serializer.DeserializeAsync(stream);
                return new CacheResult<T>.Success(value);
            }
        }
        catch (Exception ex)
        {
            return new CacheResult<T>.Error(ex.Message);
        }
    }

    public async Task<bool> StoreAsync<T>(string key, T value, ICacheSerializer<T> serializer)
    {
        try
        {
            var fullPath = Path.Combine(_directory, KeyToFilePath(key));
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }

            using (FileStream stream = File.Create(fullPath))
            {
                await serializer.SerializeAsync(value, stream);
            }

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
