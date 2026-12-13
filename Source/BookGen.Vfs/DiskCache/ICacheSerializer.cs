//-----------------------------------------------------------------------------
// (c) 2019-2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace BookGen.Vfs.DiskCache;

public interface ICacheSerializer<T>
{
    Task SerializeAsync(T value, Stream target, CancellationToken cancellationToken);
    Task<T> DeserializeAsync(Stream source, CancellationToken cancellationToken);
}
