//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Vfs;

public interface IWritableFileSystem : IReadOnlyFileSystem
{
    TextWriter CreateTextWriter(string path);
    Stream CreateWriteStream(string path);
    Stream OpenStream(string path, FileMode mode);
    void WriteAllText(string path, string content);
    Task WriteAllTextAsync(string path, string content);
    void Delete(string path);
    Task CopyToAsync(string path, string destination);
    void MoveFile(string path, string destination);
    void CreateDirectoryIfNotExist(string path);
}
